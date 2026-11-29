#!/usr/bin/env python3
"""Apply (or roll back) the 63 alt-text edits in drafts/alt-text-posts.json.

DRY RUN by default, and OFFLINE: checks the 63 drafts (non-empty, unique posts, old != new, the
            rewrite works on a sample image line) and lists them. No network, no key.
  --online    dry run that also fetches each post's current raw (public read-only GETs, 1/s) and
            reports which edits still apply.
  --apply     needs AA_BASE, AA_API_KEY and AA_API_USER in the environment.
              Saves every post's current raw to rollback/alt-text-raws/<post_id>.md
              BEFORE editing, and skips any post whose raw no longer contains the old alt.
  --rollback  puts back the saved raws.
The key is read from the environment and is never printed.
"""
import json, os, re, sys, time, urllib.request
HERE = os.path.dirname(os.path.abspath(__file__))
DRAFTS = json.load(open(os.path.join(HERE, "drafts/alt-text-posts.json")))
SAVE = os.path.join(HERE, "rollback/alt-text-raws")
mode = "apply" if "--apply" in sys.argv else "rollback" if "--rollback" in sys.argv else "online" if "--online" in sys.argv else "dry"
# Contains "bot" so Discourse serves the crawler view and logs it as a tool, not a member.
UA = "AliArchiveAltTextBot/1.0 (+https://aliarchive.org; owner maintenance tool)"
base = os.environ.get("AA_BASE", "https://aliarchive.org").rstrip("/")

def call(method, path, body=None):
    if mode == "dry":
        raise RuntimeError("offline dry run must not touch the network")
    h = {"User-Agent": UA}
    if mode in ("apply", "rollback"):
        h.update({"Api-Key": os.environ["AA_API_KEY"], "Api-Username": os.environ.get("AA_API_USER", "system")})
    data = None
    if body is not None:
        data = json.dumps(body).encode(); h["Content-Type"] = "application/json"
    time.sleep(2.0)  # stay well under Discourse's API rate limits (60/min for admin keys; a GET + PUT per post)
    r = urllib.request.urlopen(urllib.request.Request(base + path, data=data, method=method, headers=h), timeout=30)
    return r.read().decode()

def new_raw(raw, d):
    for old, new in zip(d["old_alt"], d["new_alt"]):
        raw = re.sub(r"!\[" + re.escape(old) + r"(\|[^\]]*)?\]", lambda m: "![" + new + (m.group(1) or "") + "]", raw)
    return raw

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

if __name__ != "__main__":
    pass
elif mode == "dry":
    problems = check_drafts(DRAFTS)
    for d in DRAFTS:
        print(f"would edit t/{d['topic_id']}/{d['post_number']} (post {d['post_id']}): {d['old_alt']} -> {d['new_alt']}")
    print("\n".join(problems) if problems else f"offline dry run: {len(DRAFTS)} drafts OK (no network used; --online to check live raws)")
    sys.exit(1 if problems else 0)

done = skipped = 0
if __name__ == "__main__":
    os.makedirs(SAVE, exist_ok=True)
for d in (DRAFTS if __name__ == "__main__" else []):
    pid = d["post_id"]
    if mode == "rollback":
        f = os.path.join(SAVE, f"{pid}.md")
        if not os.path.exists(f): continue
        call("PUT", f"/posts/{pid}.json", {"post": {"raw": open(f).read(), "edit_reason": "Roll back alt-text edit"}}); done += 1
        continue
    if mode in ("apply", "rollback"):
        # With an API key, /raw/ is an HTML route: Discourse can 302 it (e.g. to the key user's profile when a
        # required user field is empty), and the redirected page would silently look like "old alt not found".
        # /posts/{id}.json is the API route and returns the raw markdown directly.
        raw = json.loads(call("GET", f"/posts/{pid}.json"))["raw"]
    else:
        raw = call("GET", f"/raw/{d['topic_id']}/{d['post_number']}")
    upd = new_raw(raw, d)
    if upd == raw:
        print(f"skip t/{d['topic_id']}: old alt not found (already applied or edited)"); skipped += 1; continue
    if mode == "online":
        print(f"would edit t/{d['topic_id']}/{d['post_number']} (post {pid}): {d['old_alt']} -> {d['new_alt']}"); done += 1; continue
    open(os.path.join(SAVE, f"{pid}.md"), "w").write(raw)
    call("PUT", f"/posts/{pid}.json", {"post": {"raw": upd, "edit_reason": "Accessibility: descriptive image alt text"}}); done += 1
if __name__ == "__main__":
    print(f"{mode}: {done} posts, {skipped} skipped")
