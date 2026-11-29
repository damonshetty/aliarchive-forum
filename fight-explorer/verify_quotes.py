#!/usr/bin/env python3
"""Re-check every quote in data/evidence.json against the source text as read (local cache only).

The cache (full archive pages and the search-index excerpts) is NOT committed: it is other people's
copyrighted text. Point --cache at a folder with <source-id>.txt files and/or excerpts.json.
Bracketed letters ([M]iami) are drop capitals; '...' splits a quote into parts that must appear in order.
"""
import argparse, json, re, sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
ap = argparse.ArgumentParser(); ap.add_argument("--cache", required=True); a = ap.parse_args()
cache = Path(a.cache)
texts = json.loads((cache / "excerpts.json").read_text()) if (cache / "excerpts.json").exists() else {}
for p in cache.glob("*.txt"):
    texts.setdefault(p.stem, p.read_text())
norm = lambda s: re.sub(r"\s+", " ", s.replace("\u2019", "'").replace("\u2018", "'").replace("\u201c", '"').replace("\u201d", '"').replace("\u2014", "--").replace("\u00ed", "'")).strip().lower()
ev = json.loads((HERE / "data/evidence.json").read_text())["fights"]
ok = bad = missing = 0
for no, fields in ev.items():
    for field, e in fields.items():
        if field.startswith("_"): continue
        cites = list(e.get("cites", [])) + [c for r in e.get("readings", []) for c in r["cites"]] + list(e.get("differs", []))
        for sid, q in cites:
            t = texts.get(sid)
            if t is None: missing += 1; print(f"NO CACHE #{no} {field} {sid}"); continue
            # Newspaper columns break words at line ends ("Mon-" / "day") and the OCR drops the hyphen, so a quote is
            # compared with all whitespace and hyphens ignored; the words and their order must still match exactly.
            squash = lambda x: re.sub(r"[\s-]+", "", norm(x))
            tt = squash(t); pos = 0; good = True
            for part in [squash(re.sub(r"\[(\w)\]", "", x)) for x in q.split("...")]:
                i = tt.find(part, pos)
                if i < 0: good = False; break
                pos = i + len(part)
            if good: ok += 1
            else: bad += 1; print(f"NOT FOUND #{no} {field} {sid}: {q[:80]}")
print(f"quotes found verbatim: {ok}, not found: {bad}, no cached text: {missing}")
sys.exit(1 if bad else 0)
