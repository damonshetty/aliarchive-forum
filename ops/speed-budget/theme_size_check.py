#!/usr/bin/env python3
"""Static theme budget: gzip size of the theme's own JS, CSS and data assets.

Deterministic, runs on every PR with no network. The Lighthouse job measures
what the live site actually ships; this one stops a PR from bloating the theme
before it is ever deployed.
"""
import gzip, json, re, sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
BUDGET = json.loads((Path(__file__).with_name("budget.json")).read_text())["theme_source"]


def strip_scss_comments(text):
    """SCSS comments are not shipped (Discourse compiles and minifies), so they don't count against the budget.
    Only /* */ blocks and whole-line // comments are removed, so url(//host) and strings are untouched."""
    text = re.sub(r"/\*.*?\*/", "", text, flags=re.S)
    return re.sub(r"(?m)^[ \t]*//.*$", "", text)


def gz(p):
    data = p.read_bytes()
    if p.suffix == ".scss":
        data = strip_scss_comments(data.decode("utf-8")).encode("utf-8")
    return len(gzip.compress(data, 9))


def main():
    fails, rows = [], []
    for group, spec in BUDGET.items():
        files = sorted({f for pat in spec["globs"] for f in ROOT.glob(pat) if f.is_file()})
        total = sum(gz(f) for f in files)
        ok = total <= spec["max_gzip_bytes"]
        rows.append(f"| {group} | {len(files)} | {total:,} | {spec['max_gzip_bytes']:,} | {'PASS' if ok else 'FAIL'} |")
        if not ok:
            fails.append(f"{group}: {total} > {spec['max_gzip_bytes']}")
    print("| Group | Files | gzip bytes | Budget | |\n|---|---:|---:|---:|---|\n" + "\n".join(rows))
    if fails:
        print("THEME BUDGET FAILED: " + "; ".join(fails))
        return 1
    print("THEME BUDGET PASSED")
    return 0


if __name__ == "__main__":
    sys.exit(main())
