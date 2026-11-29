#!/usr/bin/env python3
"""Alert on a TREND, not on one noisy Lighthouse run.

run_budget.py --summary-out writes lh-summary.json for each scheduled run. This script compares the current summary with the
previous scheduled run's and says ALERT only when BOTH have soft breaches (two consecutive scheduled medians under the floor,
slow-runner pages excluded). A hard failure (a deterministic limit) alerts at once.

  trend_alert.py --current lh-summary.json [--previous prev/lh-summary.json]
Exit codes: 0 = no alert, 10 = alert. The workflow turns 10 into one GitHub issue (only if none is already open).
"""
import argparse, json, sys
from pathlib import Path


def decide(current, previous):
    """Returns (alert, reason)."""
    if current.get("hard_fails"):
        return True, "deterministic limit failed: " + "; ".join(current["hard_fails"])
    cur = set(current.get("soft_breaches", []))
    if not cur:
        return False, "no soft breaches in the current run"
    if previous is None:
        return False, "soft breaches in the current run, but no previous scheduled run to confirm a trend"
    prev = previous.get("soft_breaches", [])
    if not prev:
        return False, "soft breaches in the current run only (previous run was clean): not a trend yet"
    return True, "soft breaches in two consecutive scheduled runs: " + "; ".join(sorted(cur))


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--current", required=True)
    ap.add_argument("--previous")
    args = ap.parse_args()
    current = json.loads(Path(args.current).read_text())
    previous = json.loads(Path(args.previous).read_text()) if args.previous and Path(args.previous).exists() else None
    alert, reason = decide(current, previous)
    print(("ALERT: " if alert else "OK: ") + reason)
    return 10 if alert else 0


if __name__ == "__main__":
    sys.exit(main())
