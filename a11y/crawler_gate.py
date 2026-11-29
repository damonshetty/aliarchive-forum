#!/usr/bin/env python3
"""Crawler-view gate: the no-JS view comes from core Discourse templates, so it cannot meet the full gate.
It must not get WORSE than the recorded baseline (crawler-baseline.json): no new rule, no more nodes, no worse
impact, no page losing its h1, no more images without alt, and every page must load.
Usage: python3 crawler_gate.py results-crawler.json [crawler-baseline.json]"""
import json, os, sys

RANK = {None: 0, "minor": 1, "moderate": 2, "serious": 3, "critical": 4}


def gate(results, baseline):
    fails, pages = [], baseline["pages"]
    for key in pages:
        if key not in results:
            fails.append(f"{key}: missing from the results")
    for key, o in results.items():
        b = pages.get(key)
        if b is None:
            fails.append(f"{key}: not in the baseline"); continue
        if "error" in o:
            fails.append(f"{key}: page failed to load ({o['error'][:80]})"); continue
        for v in o.get("axe", []):
            bv = b["axe"].get(v["id"])
            if bv is None:
                fails.append(f"{key}: new axe violation {v['id']} ({v.get('impact')}, {v['nodes']} nodes)")
            elif v["nodes"] > bv["nodes"] or RANK.get(v.get("impact"), 5) > RANK.get(bv["impact"], 5):
                fails.append(f"{key}: {v['id']} got worse ({bv['impact']} x{bv['nodes']} -> {v.get('impact')} x{v['nodes']})")
        d = o.get("dom", {})
        if b["h1"] and not d.get("h1"):
            fails.append(f"{key}: lost its h1")
        if len(d.get("imgsNoAlt", [])) > b["imgsNoAlt"]:
            fails.append(f"{key}: more images without alt ({len(d['imgsNoAlt'])} > {b['imgsNoAlt']})")
        if d and d.get("scrollW", 0) > d.get("clientW", 10**6):
            fails.append(f"{key}: horizontal scroll ({d['scrollW']} > {d['clientW']} px)")
    return fails


if __name__ == "__main__":
    here = os.path.dirname(os.path.abspath(__file__))
    res = json.load(open(sys.argv[1]))
    base = json.load(open(sys.argv[2] if len(sys.argv) > 2 else os.path.join(here, "crawler-baseline.json")))
    fails = gate(res, base)
    print(f"{len(res)} crawler-view checks against the baseline")
    if fails:
        print("CRAWLER GATE FAILED:\n  " + "\n  ".join(fails)); sys.exit(1)
    print("CRAWLER GATE PASSED (no regression from the core-template baseline)")
