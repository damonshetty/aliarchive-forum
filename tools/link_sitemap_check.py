#!/usr/bin/env python3
"""Link + sitemap check (manual run only, no schedule).
1) Every link in the first post of every public topic resolves (internal /t/ links checked
   against the live topic list; external links via HEAD/GET).
2) Sitemap topic count == number of public (listed) topics. Unlisted drafts are excluded by design.
Usage: python3 tools/link_sitemap_check.py [--seed] [--no-external]"""
import re, sys, json, urllib.request, urllib.error, concurrent.futures as cf
BASE = __import__("os").environ.get("ALIARCHIVE_BASE", "https://aliarchive.org"); UA = "Mozilla/5.0 AliArchiveLinkCheck"
def req(u, method="GET", js=False):
    q = urllib.request.Request(u, method=method, headers={"User-Agent": UA, **({"Accept": "application/json"} if js else {})})
    return urllib.request.urlopen(q, timeout=25)
def getj(p): return json.load(req(BASE + p, js=True))
topics, page = [], 0
while True:
    t = getj(f"/latest.json?page={page}")["topic_list"]["topics"]
    if not t: break
    topics += t; page += 1
sm = req(BASE + "/sitemap_1.xml").read().decode()
sm_ids = {int(x) for x in re.findall(r"/t/[^/<]+/(\d+)", sm)}
def visible(tid):
    try: return getj(f"/t/{tid}.json").get("visible", False)
    except Exception: return False
cand = {t["id"] for t in topics} | sm_ids
with cf.ThreadPoolExecutor(8) as ex: public = {t for t, v in zip(sorted(cand), ex.map(visible, sorted(cand))) if v}
links = []
for tid in sorted(public):
    cooked = getj(f"/t/{tid}.json")["post_stream"]["posts"][0]["cooked"]
    links += [(tid, h) for h in re.findall(r'href="([^"#]+)', cooked)]
if "--seed" in sys.argv: links.append((0, "https://en.wikipedia.org/wiki/This_page_does_not_exist_aa_seed_404"))
def check(item):
    tid, h = item
    if h.startswith("mailto:"): return None
    u = BASE + h if h.startswith("/") else h
    if u.startswith(BASE) and "--no-external" not in sys.argv or u.startswith(BASE):
        m = re.search(r"/t/(?:[^/]+/)?(\d+)", u)
        if m and "/uploads/" not in u:
            return None if int(m.group(1)) in public else (tid, h, "internal topic not public")
    elif "--no-external" in sys.argv: return None
    for meth in ("HEAD", "GET"):
        try: req(u, meth); return None
        except urllib.error.HTTPError as e:
            if e.code == 403 and meth == "GET": warn.append((tid, h, "403 bot-blocked, check by hand")); return None
            if meth == "GET" or e.code not in (403, 405): return (tid, h, e.code)
        except Exception as e: return (tid, h, type(e).__name__)
warn = []
seen = {}
for it in links: seen.setdefault(it[1], it)
with cf.ThreadPoolExecutor(8) as ex: bad = [r for r in ex.map(check, seen.values()) if r]
print(f"public topics: {len(public)} | unique links checked: {len(seen)} | bad: {len(bad)}")
for b in bad: print("  BAD", b)
for w in warn: print("  WARN", w)
print(f"sitemap topics: {len(sm_ids)} | missing from sitemap: {sorted(public - sm_ids)} | in sitemap but not public: {sorted(sm_ids - public)}")
sys.exit(1 if bad or sm_ids != public else 0)
