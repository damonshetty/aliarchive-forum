#!/usr/bin/env python3
"""Completeness check: every fight in content/ali-fight-record.csv has date, opponent,
result, method and matches theme/assets/explorerdata.js (the live record explorer).
Source for the whole record: Wikipedia "Muhammad Ali" professional boxing record (see CSV README).
Usage: python3 tools/check_record.py [--seed]   (--seed corrupts one row in memory to prove detection)"""
import csv, json, re, sys, os
R = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
rows = list(csv.DictReader(open(f"{R}/content/ali-fight-record.csv")))
js = open(f"{R}/theme/assets/explorerdata.js").read()
ex = json.loads(js[js.index("[["): js.rindex("]]") + 2])
if "--seed" in sys.argv: ex[20][2] = "Wrong Name"
errs = []
if len(rows) != 61: errs.append(f"CSV has {len(rows)} fights, expected 61")
if len(ex) != len(rows): errs.append(f"explorer has {len(ex)} fights, CSV {len(rows)}")
for r, e in zip(rows, ex):
    for k in ("date", "opponent", "result", "method", "record_after"):
        if not r[k].strip(): errs.append(f"#{r['no']} missing {k}")
    for k, i in (("no", 0), ("date", 1), ("opponent", 2), ("result", 3), ("method", 4), ("record_after", 8)):
        if r[k].strip() != str(e[i]).strip(): errs.append(f"#{r['no']} {k}: CSV {r[k]!r} vs explorer {e[i]!r}")
    if not re.match(r"^\d+-\d+$", r["record_after"]): errs.append(f"#{r['no']} bad record {r['record_after']}")
w = sum(r["result"] == "W" for r in rows); l = sum(r["result"] == "L" for r in rows)
if (w, l) != (56, 5): errs.append(f"W-L is {w}-{l}, expected 56-5")
print("\n".join(errs) or f"OK: 61 fights, 56-5, CSV and explorer match")
sys.exit(1 if errs else 0)
