#!/usr/bin/env python3
"""Apply (or roll back) the 63 alt-text edits in drafts/alt-text-posts.json.

DRY RUN by default, and OFFLINE: checks the 63 drafts (non-empty, unique posts, old != new, the
            rewrite works on a sample image line) and lists them. No network, no key.
  --online    read-only check: fetches each post through the JSON API (GET /posts/<id>.json, no key,
              one call every 2 s) and reports which edits still apply.
  --apply     needs AA_BASE, AA_API_KEY and AA_API_USER in the environment.
              Saves every post's current raw to rollback/alt-text-raws/<post_id>.md
              BEFORE editing, and skips any post whose raw no longer contains the old alt.
  --rollback  puts back the saved raws.

Safety rules (all tested offline in test_apply_alt_text.py):
  * Redirects are never followed. The JSON API doesn't redirect, so a redirect means something is wrong
    (for example Discourse sending a key user to their profile), and following it could hand the API key
    to another host. A redirect stops the run.
  * A 404, any other HTTP error, a redirect, a network error or a non-JSON answer STOPS the run with
    "edited N, skipped N, not done N" and exit code 2. Posts already edited keep their rollback raws.
  * A 429 is retried up to 5 times, waiting for Retry-After (or 2, 4, 8 ... s), capped at 60 s per wait.
  * A run that changes nothing (--apply: 0 edited; --online: 0 still to do; --rollback: 0 restored)
    exits with code 3 and says so.
  * Alt text is only rewritten outside code (fenced and inline) and outside quotes ([quote] blocks and
    "> " lines), and each old alt must appear exactly once there; otherwise the run stops.
The key is read from the environment and is never printed.
"""
import email.utils, json, os, re, sys, time, urllib.error, urllib.request

HERE = os.path.dirname(os.path.abspath(__file__))
with open(os.path.join(HERE, "drafts/alt-text-posts.json")) as _f:
    DRAFTS = json.load(_f)
SAVE = os.path.join(HERE, "rollback/alt-text-raws")
# Contains "bot" so Discourse serves the crawler view and logs it as a tool, not a member.
UA = "AliArchiveAltTextBot/1.0 (+https://aliarchive.org; owner maintenance tool)"
DELAY = 2.0          # seconds between calls: a GET + PUT per post stays well under 60/min
MAX_429_RETRIES = 5
MAX_WAIT = 60.0      # cap for any single 429 wait
EXIT_OK, EXIT_STOPPED, EXIT_NOTHING = 0, 2, 3


class Stop(Exception):
    """A post could not be fetched or saved; the run stops here."""


class RedirectRefused(urllib.error.HTTPError):
    pass


class NoRedirect(urllib.request.HTTPRedirectHandler):
    """Never follow a redirect: the API key must not travel to wherever a Location header points."""
    def redirect_request(self, req, fp, code, msg, headers, newurl):
        raise RedirectRefused(req.full_url, code, f"redirect refused ({code} to {newurl})", headers, fp)


OPENER = urllib.request.build_opener(NoRedirect)


def retry_after(headers, attempt):
    v = (headers or {}).get("Retry-After") if headers is not None else None
    wait = None
    if v:
        v = v.strip()
        if v.isdigit():
            wait = float(v)
        else:
            try:
                wait = max(0.0, email.utils.parsedate_to_datetime(v).timestamp() - time.time())
            except (TypeError, ValueError):
                wait = None
    if wait is None:
        wait = 2.0 * (2 ** attempt)
    return min(wait, MAX_WAIT)


def call(base, method, path, body=None, key=None, user=None, sleep=time.sleep, out=print):
    """One API call. Returns the decoded body. Raises Stop with a plain reason on any failure."""
    h = {"User-Agent": UA, "Accept": "application/json"}
    if key:
        h.update({"Api-Key": key, "Api-Username": user or "system"})
    data = None
    if body is not None:
        data = json.dumps(body).encode(); h["Content-Type"] = "application/json"
    for attempt in range(MAX_429_RETRIES + 1):
        sleep(DELAY)
        try:
            with OPENER.open(urllib.request.Request(base + path, data=data, method=method, headers=h), timeout=30) as r:
                return r.read().decode()
        except RedirectRefused as e:
            raise Stop(f"{method} {path}: {e.msg}")
        except urllib.error.HTTPError as e:
            if e.code == 429 and attempt < MAX_429_RETRIES:
                wait = retry_after(e.headers, attempt)
                out(f"  429 on {method} {path}: waiting {wait:.0f} s (retry {attempt + 1} of {MAX_429_RETRIES})")
                sleep(wait); continue
            raise Stop(f"{method} {path}: HTTP {e.code}" + (" (still rate-limited after retries)" if e.code == 429 else ""))
        except (urllib.error.URLError, OSError) as e:
            raise Stop(f"{method} {path}: network error ({getattr(e, 'reason', e)})")
    raise Stop(f"{method} {path}: gave up")  # not reached


def fetch_raw(base, pid, key=None, user=None, sleep=time.sleep, out=print):
    txt = call(base, "GET", f"/posts/{pid}.json", key=key, user=user, sleep=sleep, out=out)
    try:
        raw = json.loads(txt)["raw"]
    except (ValueError, KeyError, TypeError):
        raise Stop(f"GET /posts/{pid}.json: not a post JSON with a raw field (got {txt[:40]!r}...)")
    if not isinstance(raw, str):
        raise Stop(f"GET /posts/{pid}.json: raw is not text")
    return raw


# ---------- rewriting only outside code and quotes ----------
FENCE = re.compile(r"^ {0,3}(`{3,}|~{3,})")


def protected_spans(raw):
    """(start, end) spans that must not be touched: fenced code, inline code, [quote] blocks (nested), '>' lines."""
    spans, pos, fence = [], 0, None
    lines = raw.splitlines(keepends=True)
    for ln in lines:  # fenced code blocks (an unclosed fence runs to the end)
        m = FENCE.match(ln)
        if fence is None and m:
            fence = (m.group(1)[0], len(m.group(1)), pos)
        elif fence is not None and m and m.group(1)[0] == fence[0] and len(m.group(1)) >= fence[1] and not ln.strip().strip(fence[0]):
            spans.append((fence[2], pos + len(ln))); fence = None
        elif fence is None and re.match(r"^ {0,3}>", ln):
            spans.append((pos, pos + len(ln)))
        pos += len(ln)
    if fence is not None:
        spans.append((fence[2], len(raw)))
    inside = lambda i: any(a <= i < b for a, b in spans)
    depth, start = 0, None  # [quote] blocks, nested, outside fences
    for m in re.finditer(r"\[quote(?:=[^\]]*)?\]|\[/quote\]", raw, flags=re.I):
        if inside(m.start()): continue
        if m.group(0).lower().startswith("[quote"):
            if depth == 0: start = m.start()
            depth += 1
        elif depth:
            depth -= 1
            if depth == 0: spans.append((start, m.end()))
    if depth:
        spans.append((start, len(raw)))
    for m in re.finditer(r"(`+)(?!`).+?(?<!`)\1(?!`)", raw, flags=re.S):  # inline code
        if not inside(m.start()): spans.append((m.start(), m.end()))
    return sorted(spans)


def new_raw(raw, d, counts=None):
    """Rewrite each old alt to its new alt outside protected spans. counts (dict) gets old alt -> matches."""
    spans, out, last = protected_spans(raw), [], 0
    pieces = []
    for a, b in spans:
        if a < last: a = last
        if a >= b: continue
        pieces.append((False, raw[last:a])); pieces.append((True, raw[a:b])); last = b
    pieces.append((False, raw[last:]))
    for old, new in zip(d["old_alt"], d["new_alt"]):
        rx = re.compile(r"!\[" + re.escape(old) + r"(\|[^\]]*)?\]")
        n = 0
        for i, (prot, text) in enumerate(pieces):
            if prot: continue
            text, k = rx.subn(lambda m: "![" + new + (m.group(1) or "") + "]", text)
            pieces[i] = (prot, text); n += k
        if counts is not None: counts[old] = n
    return "".join(t for _, t in pieces)


def check_drafts(drafts):
    """Offline checks; returns a list of problems (empty = fine)."""
    problems, seen = [], set()
    for d in drafts:
        pid = d.get("post_id")
        if pid in seen: problems.append(f"post {pid}: listed twice")
        seen.add(pid)
        if len(d["old_alt"]) != len(d["new_alt"]): problems.append(f"post {pid}: old/new alt counts differ")
        for old, new in zip(d["old_alt"], d["new_alt"]):
            if not new.strip(): problems.append(f"post {pid}: empty new alt")
            if old == new: problems.append(f"post {pid}: new alt equals old")
            if any(c in new for c in "[]|"): problems.append(f"post {pid}: new alt contains [ ] or |")
            sample = f"Intro\n![{old}|600x400](upload://x.jpeg)\n"
            if new_raw(sample, {"old_alt": [old], "new_alt": [new]}) != f"Intro\n![{new}|600x400](upload://x.jpeg)\n":
                problems.append(f"post {pid}: rewrite failed on the sample line")
    return problems


def _read(path):
    with open(path) as fh:
        return fh.read()


def run(mode, drafts, base, key=None, user=None, save=SAVE, sleep=time.sleep, out=print):
    """Returns the exit code. Never prints the key."""
    base = base.rstrip("/")
    if mode == "dry":
        problems = check_drafts(drafts)
        for d in drafts:
            out(f"would edit t/{d['topic_id']}/{d['post_number']} (post {d['post_id']}): {d['old_alt']} -> {d['new_alt']}")
        out("\n".join(problems) if problems else f"offline dry run: {len(drafts)} drafts OK (no network used; --online to check live raws)")
        return 1 if problems else EXIT_OK
    if mode in ("apply", "rollback") and not key:
        out("AA_API_KEY is not set"); return EXIT_STOPPED
    os.makedirs(save, exist_ok=True)
    done = skipped = 0
    total = len(drafts)
    verb = {"apply": "edited", "online": "still to do", "rollback": "restored"}[mode]
    for i, d in enumerate(drafts):
        pid = d["post_id"]
        try:
            if mode == "rollback":
                f = os.path.join(save, f"{pid}.md")
                if not os.path.exists(f): skipped += 1; continue
                call(base, "PUT", f"/posts/{pid}.json", {"post": {"raw": _read(f), "edit_reason": "Roll back alt-text edit"}},
                     key=key, user=user, sleep=sleep, out=out)
                done += 1; continue
            raw = fetch_raw(base, pid, key=key if mode == "apply" else None, user=user, sleep=sleep, out=out)
            counts = {}
            upd = new_raw(raw, d, counts)
            if any(n > 1 for n in counts.values()):
                raise Stop(f"post {pid}: an old alt appears more than once outside code and quotes ({counts}); not editing")
            if upd == raw:
                out(f"skip t/{d['topic_id']}: old alt not found outside code and quotes (already applied or edited)"); skipped += 1; continue
            if mode == "online":
                out(f"would edit t/{d['topic_id']}/{d['post_number']} (post {pid}): {d['old_alt']} -> {d['new_alt']}"); done += 1; continue
            with open(os.path.join(save, f"{pid}.md"), "w") as fh:
                fh.write(raw)
            call(base, "PUT", f"/posts/{pid}.json", {"post": {"raw": upd, "edit_reason": "Accessibility: descriptive image alt text"}},
                 key=key, user=user, sleep=sleep, out=out)
            done += 1
        except Stop as e:
            out(f"STOPPED at post {pid} (t/{d['topic_id']}/{d['post_number']}): {e}")
            out(f"{mode}: {verb} {done}, skipped {skipped}, not done {total - i} of {total} (this post and every one after it). Exit {EXIT_STOPPED}.")
            return EXIT_STOPPED
    out(f"{mode}: {verb} {done}, skipped {skipped}, of {total}")
    if done == 0:
        out(f"{mode}: NOTHING CHANGED" + (" (every post skipped: already applied, or the fetched text isn't the post)" if mode != "rollback" else " (no saved raws)") + f". Exit {EXIT_NOTHING}.")
        return EXIT_NOTHING
    return EXIT_OK


if __name__ == "__main__":
    argv = sys.argv[1:]
    m = "apply" if "--apply" in argv else "rollback" if "--rollback" in argv else "online" if "--online" in argv else "dry"
    sys.exit(run(m, DRAFTS, os.environ.get("AA_BASE", "https://aliarchive.org"),
                 key=os.environ.get("AA_API_KEY") if m in ("apply", "rollback") else None,
                 user=os.environ.get("AA_API_USER", "system")))
