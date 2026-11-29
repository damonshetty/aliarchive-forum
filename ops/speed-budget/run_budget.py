#!/usr/bin/env python3
"""Ali Archive speed budget.

Runs Lighthouse (median of N runs) on the home page, topic pages and the
theme's own assets, then checks the result against budget.json.

  run_budget.py --record          measure and write baseline.json (no check)
  run_budget.py                   measure and check against budget.json
  run_budget.py --from-dir DIR    re-check saved Lighthouse JSON (no network)

This is a MONITOR of the live site, not a gate on a pull request:
  * HARD limits (exit 1) are only the deterministic ones: theme bytes, theme requests, third-party hosts.
  * SOFT limits (Lighthouse scores, LCP, TBT, CLS, total bytes) never fail the run. A breach is a WARN, and is written to the
    summary file so trend_alert.py can raise an alert after two consecutive scheduled medians are under the floor.
  * Each page is the median of N runs (default 5). A run on a slow runner (Lighthouse benchmarkIndex below SLOW_BENCHMARK) is
    discarded and repeated; if not enough good runs can be had, the page is marked runner_slow and its soft breaches don't count.
  * --strict makes soft breaches fail too (local use).

Read-only: plain GETs of public pages, nothing is clicked, the cookie banner
is never accepted, so no analytics is loaded or sent.
"""
import argparse, json, os, shutil, statistics, subprocess, sys, tempfile
from datetime import datetime, timezone
from pathlib import Path
from urllib.parse import urlparse

HERE = Path(__file__).resolve().parent
PAGES = json.loads((HERE / "pages.json").read_text())
FORMS = ["mobile", "desktop"]
# Deterministic metrics: the same on every run and every runner. Only these can fail the job.
HARD = ("theme_bytes", "theme_requests", "third_party_hosts")
# Lighthouse's own CPU benchmark. Below this the runner is too slow for the scores to mean anything
# (reviewer's data: failing job 1862-2404, healthy jobs 2877-4021).
SLOW_BENCHMARK = 2500
MAX_EXTRA_RUNS = 4


def theme_request(url):
    p = urlparse(url).path
    return "/theme-javascripts/" in p or ("/stylesheets/" in p and ("theme" in p or "desktop_theme" in p or "mobile_theme" in p or "common_theme" in p))


def summarise(report, site_host):
    a, c = report["audits"], report["categories"]
    reqs = a.get("network-requests", {}).get("details", {}).get("items", [])
    theme = [r for r in reqs if theme_request(r.get("url", ""))]
    third = sorted({urlparse(r["url"]).hostname for r in reqs
                    if urlparse(r.get("url", "")).hostname not in (None, site_host)
                    and not r.get("url", "").startswith("data:")})
    return {
        "performance": round(c["performance"]["score"] * 100),
        "accessibility": round(c["accessibility"]["score"] * 100),
        "best_practices": round(c["best-practices"]["score"] * 100),
        "seo": round(c["seo"]["score"] * 100),
        "lcp_ms": round(a["largest-contentful-paint"]["numericValue"]),
        "fcp_ms": round(a["first-contentful-paint"]["numericValue"]),
        "tbt_ms": round(a["total-blocking-time"]["numericValue"]),
        "cls": round(a["cumulative-layout-shift"]["numericValue"], 3),
        "total_bytes": round(a["total-byte-weight"]["numericValue"]),
        "requests": len(reqs),
        "theme_bytes": sum(r.get("transferSize", 0) for r in theme),
        "theme_requests": len(theme),
        "third_party_hosts": third,
        "benchmark_index": round(report.get("environment", {}).get("benchmarkIndex", 0) or 0),
    }


def median_of(runs):
    out = {}
    for k in runs[0]:
        if k == "third_party_hosts":
            out[k] = sorted({h for r in runs for h in r[k]})
        else:
            out[k] = statistics.median(r[k] for r in runs)
            out[k] = round(out[k], 3) if k == "cls" else round(out[k])
    return out


def run_lighthouse(url, form, path):
    chrome = os.environ.get("CHROME_PATH") or shutil.which("google-chrome") or shutil.which("chromium")
    cmd = ["lighthouse", url, "--quiet", "--output=json", f"--output-path={path}",
           "--only-categories=performance,accessibility,best-practices,seo",
           "--chrome-flags=--headless=new --no-sandbox --disable-gpu"]
    if form == "desktop":
        cmd.append("--preset=desktop")
    env = dict(os.environ, CHROME_PATH=chrome) if chrome else os.environ
    for attempt in range(3):  # Lighthouse occasionally fails to attach to Chrome; retry
        r = subprocess.run(cmd, env=env, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
        if r.returncode == 0 and Path(path).exists():
            return
    raise RuntimeError(f"lighthouse failed 3 times for {url} ({form})")


def pick_runs(per, runs):
    """Keep `runs` results, preferring runs from a healthy runner. Returns (kept, runner_slow)."""
    good = [r for r in per if r["benchmark_index"] >= SLOW_BENCHMARK]
    if len(good) >= runs:
        return good[:runs], False
    # Not enough healthy runs: use the best-benchmarked ones and say so.
    best = sorted(per, key=lambda r: -r["benchmark_index"])[:runs]
    return best, True


def measure(base, runs, keep_dir):
    host = urlparse(base).hostname
    results = {}
    for name, path in PAGES.items():
        for form in FORMS:
            per = []
            for i in range(runs + MAX_EXTRA_RUNS):
                out = Path(keep_dir) / f"{name}-{form}-{i}.json"
                run_lighthouse(base + path, form, out)
                per.append(summarise(json.loads(out.read_text()), host))
                if sum(r["benchmark_index"] >= SLOW_BENCHMARK for r in per) >= runs:
                    break  # enough healthy runs; the slow ones (if any) are discarded
            kept, slow = pick_runs(per, runs)
            results[f"{name}/{form}"] = median_of(kept)
            results[f"{name}/{form}"]["runner_slow"] = slow
            results[f"{name}/{form}"]["runs_used"] = f"{len(kept)} of {len(per)}"
            print(f"{name:6} {form:7} {json.dumps(results[f'{name}/{form}'])}", flush=True)
    return results


def from_dir(dirs, base):
    """Median over every raw Lighthouse JSON in one or more directories (e.g. artifacts from several runner jobs)."""
    host = urlparse(base).hostname
    results = {}
    for name in PAGES:
        for form in FORMS:
            files = sorted(f for d in dirs for f in Path(d).glob(f"{name}-{form}-*.json"))
            if not files:
                raise SystemExit(f"no Lighthouse JSON for {name}/{form} in {dirs}")
            results[f"{name}/{form}"] = median_of([summarise(json.loads(f.read_text()), host) for f in files])
    return results


def check(results, budget):
    """Returns (hard_fails, rows, soft_breaches).

    hard_fails: deterministic metrics over their limit (these fail the run).
    soft_breaches: everything else over its limit, except on a page measured on a slow runner (those are listed as "slow runner").
    """
    hard, soft, rows = [], [], []
    for key, m in results.items():
        b = budget["pages"].get(key, {})
        slow = bool(m.get("runner_slow"))
        for metric, limit in b.items():
            v = m[metric]
            if metric == "third_party_hosts":
                ok = len(v) <= limit
                shown = f"{len(v)} ({', '.join(v) or 'none'})"
            elif metric in ("performance", "accessibility", "best_practices", "seo"):
                ok, shown = v >= limit, str(v)
            else:
                ok, shown = v <= limit, str(v)
            op = "≥ " if metric in ("performance", "accessibility", "best_practices", "seo") else "≤ "
            if ok:
                status = "PASS"
            elif metric in HARD:
                status = "FAIL"
                hard.append(f"{key} {metric}={shown} limit {limit}")
            elif slow:
                status = "WARN (slow runner, not counted)"
            else:
                status = "WARN"
                soft.append(f"{key} {metric}={shown} limit {limit}")
            rows.append((key, metric, shown, op + str(limit), status))
    return hard, rows, soft


def write_summary(path, base, results, hard, soft):
    Path(path).write_text(json.dumps({
        "generated": datetime.now(timezone.utc).isoformat(timespec="seconds"),
        "base": base,
        "hard_fails": hard,
        "soft_breaches": soft,
        "performance": {k: v["performance"] for k, v in results.items()},
        "benchmark_index": {k: v.get("benchmark_index") for k, v in results.items()},
        "runner_slow_pages": sorted(k for k, v in results.items() if v.get("runner_slow")),
    }, indent=2) + "\n")


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--base", default=os.environ.get("SPEED_BASE", "https://aliarchive.org"))
    ap.add_argument("--runs", type=int, default=5)
    ap.add_argument("--record", action="store_true")
    ap.add_argument("--from-dir", nargs="+", help="re-score saved Lighthouse JSON (one or more directories)")
    ap.add_argument("--record-runner", action="store_true",
                    help="write baseline-runner.json (GitHub-runner figures) instead of checking the budget")
    ap.add_argument("--keep", help="directory to keep raw Lighthouse JSON")
    ap.add_argument("--summary-out", help="write a small JSON summary (soft breaches, benchmark) for trend_alert.py")
    ap.add_argument("--strict", action="store_true", help="soft breaches fail the run too")
    args = ap.parse_args()

    if args.from_dir:
        results = from_dir(args.from_dir, args.base)
    else:
        keep = args.keep or tempfile.mkdtemp(prefix="aa-lh-")
        Path(keep).mkdir(parents=True, exist_ok=True)
        results = measure(args.base, args.runs, keep)

    if args.record_runner:
        n = len(args.from_dir or [1])
        (HERE / "baseline-runner.json").write_text(json.dumps(
            {"base": args.base, "source": f"median of every Lighthouse run in {n} GitHub-runner job artifact(s)",
             "jobs": n, "pages": results}, indent=2) + "\n")
        print("baseline-runner.json written")
        return 0

    if args.record:
        (HERE / "baseline.json").write_text(json.dumps({"base": args.base, "runs": args.runs, "pages": results}, indent=2) + "\n")
        print("baseline.json written")
        return 0

    budget = json.loads((HERE / "budget.json").read_text())
    hard, rows, soft = check(results, budget)
    if args.summary_out:
        write_summary(args.summary_out, args.base, results, hard, soft)
    md = ["| Page | Metric | Measured | Budget | |", "|---|---|---:|---:|---|"] + [f"| {a} | {b} | {c} | {d} | {e} |" for a, b, c, d, e in rows]
    bench = ["", "Runner health (Lighthouse benchmarkIndex, median of the runs used; below %d is a slow runner):" % SLOW_BENCHMARK, ""] + [
        f"* {k}: {v.get('benchmark_index', '?')}{' (slow runner)' if v.get('runner_slow') else ''}" for k, v in results.items()]
    summary = os.environ.get("GITHUB_STEP_SUMMARY")
    if summary:
        with open(summary, "a") as f:
            f.write("## Ali Archive speed budget (live monitor)\n\n" + "\n".join(md) + "\n" + "\n".join(bench) + "\n")
    print("\n".join(md))
    print("\n".join(bench))
    if soft:
        print("\nSOFT breaches (a monitor warning, not a failure):\n  " + "\n  ".join(soft))
    if hard or (soft and args.strict):
        print("\nBUDGET FAILED:\n  " + "\n  ".join(hard + (soft if args.strict else [])))
        return 1
    print(f"\nHARD LIMITS PASSED ({len(rows)} checks, {len(soft)} soft warnings)")
    return 0


if __name__ == "__main__":
    sys.exit(main())
