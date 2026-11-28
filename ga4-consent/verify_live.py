#!/usr/bin/env python3
"""Post-install check for the LIVE site (or any site). Read-only: it only loads pages as an anonymous visitor.
Every Google analytics hit is answered locally with 204, so NOTHING is sent to Google and your GA data stays clean;
only the gtag.js script itself is fetched. Usage: python3 verify_live.py [https://aliarchive.org]"""
import re, sys, json
from urllib.parse import urlparse, parse_qs
from playwright.sync_api import sync_playwright
BASE = (sys.argv[1] if len(sys.argv) > 1 else "https://aliarchive.org").rstrip("/")
G = re.compile(r"google|gstatic|doubleclick", re.I)
bad = 0
def check(name, ok, detail=""):
    global bad; bad += (not ok); print(("PASS " if ok else "FAIL ") + name + (f" :: {detail}" if detail else ""))
def session(p):
    b = p.chromium.launch(executable_path="/usr/bin/google-chrome", args=["--no-sandbox"]); c = b.new_context(locale="en-GB", viewport={"width": 1280, "height": 800}); pg = c.new_page()
    seen = []; hits = []
    def route(r):
        u = r.request.url; seen.append(u)
        if re.match(r"https://www\.googletagmanager\.com/gtag/js\?", u): return r.continue_()
        hits.append((u, r.request.post_data)); r.fulfill(status=204, body="")
    c.route(G, route); return b, c, pg, seen, hits
def gacookies(c): return [x["name"] for x in c.cookies() if x["name"].startswith("_ga")]
with sync_playwright() as p:
    b, c, pg, seen, hits = session(p)
    pg.goto(BASE + "/latest"); pg.wait_for_timeout(3500)
    check("1 banner visible", pg.locator(".aa-consent").is_visible())
    check("2 no Google request before consent", not seen, seen)
    check("3 no _ga cookie before consent", not gacookies(c))
    pg.click('.aa-consent__btn[data-choice="denied"]'); pg.wait_for_timeout(500); pg.reload(); pg.wait_for_timeout(3000)
    check("4 after Reject: still nothing, banner gone, 'Cookie settings' link present", not seen and not gacookies(c) and not pg.locator(".aa-consent").is_visible() and pg.locator(".aa-cookie-settings__link").count() == 1)
    pg.locator(".aa-cookie-settings__link").click(); pg.wait_for_timeout(300)
    pg.click('.aa-consent__btn[data-choice="granted"]'); pg.wait_for_timeout(5000)
    js = [u for u in seen if "gtag/js" in u]
    check("5 after Accept: gtag.js loaded once, with the right ID", len(js) == 1 and "G-6GDQ93SPC9" in js[0], js)
    check("6 after Accept: _ga cookies exist", len(gacookies(c)) >= 1, gacookies(c))
    gcs = [parse_qs(urlparse(u).query).get("gcs", [None])[0] for u, _ in hits]
    check("7 collect hit shows analytics granted, ads denied (gcs=G101)", "G101" in gcs, gcs)
    pg.locator(".aa-cookie-settings__link").click(); pg.wait_for_timeout(300)
    pg.click('.aa-consent__btn[data-choice="denied"]'); pg.wait_for_timeout(800)
    check("8 withdraw: _ga cookies deleted", not gacookies(c), gacookies(c))
    b.close()
print("\nALL PASS" if not bad else f"\n{bad} FAILED"); sys.exit(1 if bad else 0)
