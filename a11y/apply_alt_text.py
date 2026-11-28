#!/usr/bin/env python3
"""Apply (or roll back) the 63 alt-text edits in drafts/alt-text-posts.json.

DRY RUN by default: prints what would change and touches nothing.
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
mode = "apply" if "--apply" in sys.argv else "rollback" if "--rollback" in sys.argv else "dry"
base = os.environ.get("AA_BASE", "https://aliarchive.org").rstrip("/")

def call(method, path, body=None):
    h = {"User-Agent": "AliArchiveAltText/1.0"}
    if mode != "dry":
        h.update({"Api-Key": os.environ["AA_API_KEY"], "Api-Username": os.environ.get("AA_API_USER", "system")})
    data = None
    if body is not None:
        data = json.dumps(body).encode(); h["Content-Type"] = "application/json"
    time.sleep(1.0)  # stay well under Discourse's API rate limits
    r = urllib.request.urlopen(urllib.request.Request(base + path, data=data, method=method, headers=h), timeout=30)
    return r.read().decode()

def new_raw(raw, d):
    for old, new in zip(d["old_alt"], d["new_alt"]):
        raw = re.sub(r"!\[" + re.escape(old) + r"(\|[^\]]*)?\]", lambda m: "![" + new + (m.group(1) or "") + "]", raw)
    return raw

done = skipped = 0
os.makedirs(SAVE, exist_ok=True)
for d in DRAFTS:
    pid = d["post_id"]
    if mode == "rollback":
        f = os.path.join(SAVE, f"{pid}.md")
        if not os.path.exists(f): continue
        call("PUT", f"/posts/{pid}.json", {"post": {"raw": open(f).read(), "edit_reason": "Roll back alt-text edit"}}); done += 1
        continue
    raw = call("GET", f"/raw/{d['topic_id']}/{d['post_number']}")
    upd = new_raw(raw, d)
    if upd == raw:
        print(f"skip t/{d['topic_id']}: old alt not found (already applied or edited)"); skipped += 1; continue
    if mode == "dry":
        print(f"would edit t/{d['topic_id']}/{d['post_number']} (post {pid}): {d['old_alt']} -> {d['new_alt']}"); done += 1; continue
    open(os.path.join(SAVE, f"{pid}.md"), "w").write(raw)
    call("PUT", f"/posts/{pid}.json", {"post": {"raw": upd, "edit_reason": "Accessibility: descriptive image alt text"}}); done += 1
print(f"{mode}: {done} posts, {skipped} skipped")
