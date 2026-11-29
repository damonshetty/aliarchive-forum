#!/usr/bin/env python3
"""Brand lint: flag Ali/ABG trademark-style slogans used as BRANDING.
Checks live site title/description, category names+descriptions, logo alt (= site title),
and theme strings. Lines that link to a thread, and fight/quiz data files (*data.js), (factual fight names, e.g. "Thrilla in Manila"
as a fight card pointing at /t/...) are reported as INFO, not hits.
Usage: python3 tools/brand_lint.py [--seed] | --files a.md b.md  (--seed injects a fake hit to prove detection)
Exit 1 if any branding hit."""
import re, sys, os, glob, json, urllib.request
R = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
BASE = os.environ.get("ALIARCHIVE_BASE", "https://aliarchive.org")
PHRASES = [r"float like a butterfly", r"sting like a bee", r"greatest of all time", r"\bG\.?O\.?A\.?T\b",
           r"\bthe greatest\b", r"I am the greatest", r"thrilla in manila", r"rumble in the jungle",
           r"rope[- ]a[- ]dope", r"\bthe champ\b", r"Muhammad Ali Enterprises"]
RX = re.compile("|".join(PHRASES), re.I)
DISCLAIM = re.compile(r"not affiliated|affiliated with|unofficial", re.I)
def get(p):
    q = urllib.request.Request(BASE + p, headers={"User-Agent": "Mozilla/5.0 AliArchiveLint", "Accept": "application/json"})
    return json.load(urllib.request.urlopen(q, timeout=30))
if "--files" in sys.argv:
    fs = sys.argv[sys.argv.index("--files") + 1:]; hits = []
    for f in fs:
        for n, line in enumerate(open(f, errors="ignore"), 1):
            m = RX.search(line)
            if m and not DISCLAIM.search(line) and "/t/" not in line: hits.append(f"{os.path.relpath(f, R)}:{n}: {m.group(0)!r}: {line.strip()[:110]}")
    print(f"BRANDING HITS in files: {len(hits)} (lines citing a /t/ thread title are factual and skipped)"); [print("  HIT", h) for h in hits]
    sys.exit(1 if hits else 0)
fields = []
site = get("/site.json"); about = get("/about.json")["about"]
fields += [("site title", about.get("title", "")), ("site description", about.get("description", "")),
           ("logo alt (site title)", about.get("title", ""))]
for c in site["categories"]:
    fields += [(f"category name {c['id']}", c["name"]), (f"category desc {c['id']}", c.get("description_text") or "")]
if "--seed" in sys.argv: fields.append(("SEEDED test field", "Float like a butterfly forum"))
hits, info = [], []
for k, v in fields:
    if RX.search(v) and not DISCLAIM.search(v): hits.append(f"{k}: {v[:100]!r}")
for f in glob.glob(f"{R}/theme/**/*", recursive=True):
    if os.path.isdir(f) or "explorerdata" in f or not f.endswith((".gjs", ".js", ".scss", ".hbs", ".json", ".yml")): continue
    for n, line in enumerate(open(f, errors="ignore"), 1):
        m = RX.search(line)
        if not m or DISCLAIM.search(line): continue
        (info if ("/t/" in line or f.endswith("data.js")) else hits).append(f"{os.path.relpath(f, R)}:{n}: {m.group(0)!r}: {line.strip()[:110]}")
print(f"BRANDING HITS: {len(hits)}"); [print("  HIT", h) for h in hits]
print(f"INFO (factual, linked to a thread): {len(info)}"); [print("  info", i) for i in info]
sys.exit(1 if hits else 0)
