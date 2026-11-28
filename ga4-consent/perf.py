#!/usr/bin/env python3
"""Page-speed cost of the consent component (pre-consent, i.e. what every first-time visitor gets).
Cold cache, CPU throttled 4x, 7 runs per page; with component vs without."""
import json, statistics, subprocess, sys, time, os, urllib.request
from playwright.sync_api import sync_playwright
B = "http://localhost:18095"; KEY = open("test-instance/.testkey").read().strip()
def api(method, path, body=None):
    r = urllib.request.Request(B + path, method=method, data=json.dumps(body).encode() if body is not None else None,
        headers={"Api-Key": KEY, "Api-Username": "ga4admin", "Content-Type": "application/json"})
    return json.load(urllib.request.urlopen(r))
def children():
    return [c["id"] for c in api("GET", "/admin/themes/2.json")["theme"]["child_themes"]]
def set_children(ids):
    api("PUT", "/admin/themes/2.json", {"theme": {"child_theme_ids": ids}})
PAGES = ["/", "/t/start-here-welcome-to-ali-archive/72"]
JS = """() => new Promise(res => {
  const o = {lcp: 0, cls: 0, fcp: 0};
  new PerformanceObserver(l => { for (const e of l.getEntries()) o.lcp = e.startTime; }).observe({type: 'largest-contentful-paint', buffered: true});
  new PerformanceObserver(l => { for (const e of l.getEntries()) if (!e.hadRecentInput) o.cls += e.value; }).observe({type: 'layout-shift', buffered: true});
  setTimeout(() => {
    const n = performance.getEntriesByType('navigation')[0];
    const f = performance.getEntriesByName('first-contentful-paint')[0];
    const r = performance.getEntriesByType('resource');
    o.fcp = f ? f.startTime : 0; o.load = n.loadEventEnd; o.dcl = n.domContentLoadedEventEnd;
    o.bytes = r.reduce((a, e) => a + (e.transferSize || 0), 0) + n.transferSize; o.requests = r.length + 1;
    o.banner = !!document.querySelector('.aa-consent');
    res(o);
  }, 2500);
})"""
def measure(p, path):
    b = p.chromium.launch(executable_path="/usr/bin/google-chrome", args=["--no-sandbox"])
    c = b.new_context(viewport={"width": 1280, "height": 800}); pg = c.new_page()
    cdp = c.new_cdp_session(pg); cdp.send("Emulation.setCPUThrottlingRate", {"rate": 4})
    pg.goto(B + path, wait_until="load")
    o = pg.evaluate(JS); b.close(); return o
out = {"with": {}, "without": {}}
orig = children()
ON = orig if 4 in orig else orig + [4]
OFF = [i for i in orig if i != 4]
samples = {(l, pth): [] for l in ("with", "without") for pth in PAGES}
with sync_playwright() as p:
    for rnd in range(4):
        for label, ids in (("without", OFF), ("with", ON)) if rnd % 2 == 0 else (("with", ON), ("without", OFF)):
            set_children(ids); time.sleep(1.5)
            for path in PAGES:
                measure(p, path)  # warm
                for _ in range(5):
                    samples[(label, path)].append(measure(p, path))
            print("round", rnd, label, flush=True)
set_children(ON)
for (label, path), runs in samples.items():
    d = {k: {"median": round(statistics.median([r[k] for r in runs]), 3), "min": round(min(r[k] for r in runs), 3), "max": round(max(r[k] for r in runs), 3)} for k in ("fcp", "lcp", "cls", "dcl", "load", "bytes", "requests")}
    d["n"] = len(runs)
    out[label][path] = d
    print(label, path, {k: v["median"] for k, v in d.items() if k != "n"})
json.dump(out, open("evidence/perf.json", "w"), indent=1)
