#!/usr/bin/env python3
"""Accessibility gate for CI: fails on any serious/critical axe violation, any violation not on the
known-upstream list, horizontal scrolling (reflow), a page with no <h1>, or an image without alt.

Usage: python3 axe_gate.py results.json
The known-upstream list holds issues from Discourse core or a third-party component that this theme
cannot fix (see README.md, 'What is left'). Each entry is capped at moderate impact; a worse impact still fails.
"""
import json, sys

KNOWN_UPSTREAM = {
    "aria-allowed-role": "a[role=img] from the third-party Topic List Thumbnails component",
    "region": "core skip-links container and the home-logo plugin outlet",
    "heading-order": "core category-list markup on /categories at mobile widths",
}
BLOCKING = {"serious", "critical"}


def gate(results):
    fails = []
    for key, o in results.items():
        if "error" in o:
            fails.append(f"{key}: page failed to load ({o['error'][:80]})"); continue
        for v in o.get("axe", []):
            if v.get("impact") in BLOCKING:
                fails.append(f"{key}: {v['id']} is {v['impact']} ({v['nodes']} nodes)")
            elif v["id"] not in KNOWN_UPSTREAM:
                fails.append(f"{key}: new axe violation {v['id']} ({v.get('impact')}, {v['nodes']} nodes)")
        d = o.get("dom", {})
        if d and d.get("scrollW", 0) > d.get("clientW", 10**6):
            fails.append(f"{key}: horizontal scroll ({d['scrollW']} > {d['clientW']} px)")
        if d and not d.get("h1"):
            fails.append(f"{key}: no h1")
        if d and d.get("imgsNoAlt"):
            fails.append(f"{key}: {len(d['imgsNoAlt'])} image(s) without alt")
    return fails


if __name__ == "__main__":
    res = json.load(open(sys.argv[1]))
    fails = gate(res)
    print(f"{len(res)} page/viewport checks")
    if fails:
        print("A11Y GATE FAILED:\n  " + "\n  ".join(fails)); sys.exit(1)
    print("A11Y GATE PASSED (known upstream issues: " + ", ".join(KNOWN_UPSTREAM) + ")")
