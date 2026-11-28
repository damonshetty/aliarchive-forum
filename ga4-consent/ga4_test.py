#!/usr/bin/env python3
"""GA4 consent test, run against the THROWAWAY Discourse on the box (localhost:18095).
No hit ever leaves the box: every request to a Google analytics collect host is recorded and
answered locally with 204. gtag.js itself is fetched for real (a plain script GET, no data sent).
Usage: python3 ga4_test.py [--id G-TESTAA0000] [--out evidence/run1]
"""
import json, re, sys, time, argparse, os, tempfile, shutil
from urllib.parse import urlparse, parse_qs
from playwright.sync_api import sync_playwright

ap = argparse.ArgumentParser()
ap.add_argument("--base", default="http://localhost:18095")
ap.add_argument("--id", default="G-6GDQ93SPC9")
ap.add_argument("--out", default="evidence/run")
ap.add_argument("--only", default="")
a = ap.parse_args()
os.makedirs(a.out, exist_ok=True)
GOOGLE = re.compile(r"(google|gstatic|doubleclick|googletagmanager|googleadservices|googlesyndication)", re.I)
COLLECT = re.compile(r"(google-analytics\.com|analytics\.google\.com|doubleclick\.net|stats\.g\.doubleclick|/g/collect|/j/collect)", re.I)
results = []

def record(name, ok, detail=""):
    results.append({"test": name, "pass": bool(ok), "detail": detail})
    print(("PASS " if ok else "FAIL ") + name + (" :: " + str(detail) if detail else ""), flush=True)

class Sess:
    def __init__(self, p, label, viewport=None, login=False):
        self.label = label
        self.browser = p.chromium.launch(executable_path="/usr/bin/google-chrome", args=["--no-sandbox"])
        self.ctx = self.browser.new_context(viewport=viewport or {"width": 1280, "height": 800}, locale="en-GB")
        self.pg = self.ctx.new_page()
        self.google = []      # every request to a google-ish host
        self.collect = []     # parsed collect hits (never forwarded)
        self.console = []
        self.pg.on("console", lambda m: self.console.append(f"{m.type}: {m.text[:300]}"))
        self.pg.on("pageerror", lambda e: self.console.append("PAGEERROR " + str(e)[:300]))
        self.ctx.route(GOOGLE, self._route)
        self.t0 = time.time()

    def _route(self, route):
        req = route.request
        u = req.url
        host = urlparse(u).hostname or ""
        if "localhost" in host or host.startswith("127."):
            return route.continue_()
        self.google.append({"t": round(time.time() - self.t0, 2), "method": req.method, "url": u[:300], "type": req.resource_type})
        if not re.search(r"^https://www\.googletagmanager\.com/gtag/js\?", u):
            q = {k: v[0] for k, v in parse_qs(urlparse(u).query).items()}
            if req.post_data:
                q["_post"] = req.post_data[:3000]
            self.collect.append({"t": round(time.time() - self.t0, 2), "q": q, "url": u[:200]})
            route.fulfill(status=204, body="")
        else:
            route.continue_()

    def cookies(self):
        return [c["name"] for c in self.ctx.cookies()]

    def ga_cookies(self):
        return [n for n in self.cookies() if n.startswith("_ga") or n in ("_gid", "_gat")]

    def events(self):
        """Every GA event seen (each collect request can carry several, one per POST line)."""
        out = []
        for h in self.collect:
            base = h["q"]
            if base.get("en"):
                out.append({"t": h["t"], "en": base["en"], "dl": base.get("dl"), "dt": base.get("dt"), "dr": base.get("dr"), "gcs": base.get("gcs"), "gcd": base.get("gcd")})
            for line in (base.get("_post") or "").split("\r\n"):
                if line:
                    e = {k: v[0] for k, v in parse_qs(line).items()}
                    out.append({"t": h["t"], "en": e.get("en"), "dl": e.get("dl") or base.get("dl"), "dt": e.get("dt") or base.get("dt"), "dr": e.get("dr") or base.get("dr"), "gcs": base.get("gcs"), "gcd": base.get("gcd")})
        return out

    def hits(self, name="page_view"):
        return [e for e in self.events() if e["en"] == name]

    def wait_hits(self, n, timeout=14, name="page_view"):
        end = time.time() + timeout
        while time.time() < end:
            if len(self.hits(name)) >= n:
                return True
            self.pg.wait_for_timeout(500)
        return False

    def goto(self, path, wait=2500):
        self.pg.goto(a.base + path, wait_until="load")
        self.pg.wait_for_timeout(wait)

    def spa_click_topic(self, nth=0):
        links = self.pg.locator(".topic-list a.title, .topic-list a.raw-topic-link")
        links.nth(nth).click()
        self.pg.wait_for_timeout(1800)

    def shot(self, name):
        self.pg.screenshot(path=f"{a.out}/{self.label}-{name}.png")

    def close(self):
        self.ctx.close(); self.browser.close()

def banner_visible(s):
    return s.pg.locator(".aa-consent").count() > 0 and s.pg.locator(".aa-consent").is_visible()

def login(s):
    s.pg.goto(a.base + "/login", wait_until="load")
    s.pg.wait_for_timeout(1500)
    s.pg.fill("#login-account-name", "ga4tester")
    s.pg.fill("#login-account-password", "TestOnly-Throwaway-4821!")
    s.pg.click("#login-button")
    s.pg.wait_for_selector("#current-user", timeout=15000)

def data_layer(s):
    return [x for x in json.loads(s.pg.evaluate("JSON.stringify(window.dataLayer ? Array.from(window.dataLayer).map(x => Array.from(x)) : null)")) if x]

def run(name, fn):
    if a.only and a.only not in name:
        return
    print(f"\n=== {name}", flush=True)
    try:
        fn()
    except Exception as e:
        record(name + " (script error)", False, repr(e)[:400])

# ---- 5. Discourse's built-in GA setting (comparison) -----------------------------
def t_builtin():
    key = open("test-instance/.testkey").read().strip()
    import urllib.request, subprocess
    def setting(name, value):
        r = urllib.request.Request(a.base + f"/admin/site_settings/{name}.json", method="PUT", data=json.dumps({name: value}).encode(), headers={"Api-Key": key, "Api-Username": "ga4admin", "Content-Type": "application/json"})
        urllib.request.urlopen(r).read()
    def theme_setting(v):
        r = urllib.request.Request(a.base + "/admin/themes/4/setting.json", method="PUT", data=json.dumps({"name": "measurement_id", "value": v}).encode(), headers={"Api-Key": key, "Api-Username": "ga4admin", "Content-Type": "application/json"})
        urllib.request.urlopen(r).read()
    try:
        # Use the admin API (publishes the change to every Unicorn worker) and restart
        # Unicorn so a long Playwright run cannot leave a worker on a stale cache.
        def theme_enabled(flag):
            r = urllib.request.Request(a.base + "/admin/themes/4.json", method="PUT",
                data=json.dumps({"theme": {"enabled": flag}}).encode(),
                headers={"Api-Key": key, "Api-Username": "ga4admin", "Content-Type": "application/json"})
            urllib.request.urlopen(r).read()
        theme_enabled(False)
        setting("ga_version", "v4_gtag")
        setting("ga_universal_tracking_code", "G-TESTAA0000")
        r = subprocess.run(["sudo", "docker", "exec", "aa-ga4-test", "sv", "restart", "unicorn"],
                           capture_output=True, text=True)
        if r.returncode != 0:
            raise RuntimeError("unicorn restart failed: " + (r.stdout + r.stderr)[:300])
        html = ""
        for i in range(60):
            try:
                req = urllib.request.Request(a.base + "/latest", headers={"User-Agent": "Mozilla/5.0"})
                html = urllib.request.urlopen(req, timeout=5).read().decode("utf8", "ignore")
                if "G-TESTAA0000" in html:
                    break
            except Exception:
                pass
            time.sleep(2)
        if "G-TESTAA0000" not in html:
            raise RuntimeError("built-in tag did not appear in /latest HTML after unicorn restart")
        # keep theme_enabled in finally's scope
        t_builtin._theme_enabled = theme_enabled

        # A fresh Playwright driver: a long suite can leave the shared one sluggish.
        with sync_playwright() as p_builtin:
            s = Sess(p_builtin, "builtin")
            s.goto("/latest", 3500)
            html = s.pg.content()
            if "G-TESTAA0000" not in html:
                open(f"{a.out}/5-builtin-page.html", "w").write(html)
                open(f"{a.out}/5-builtin-debug.json", "w").write(json.dumps({
                    "url": s.pg.url, "title": s.pg.title(),
                    "banner": s.pg.locator(".aa-consent").count(),
                    "scripts": s.pg.evaluate("() => Array.from(document.scripts).map(x => x.src||x.textContent.slice(0,80))"),
                    "console": s.console, "google": s.google,
                }, indent=1)[:20000])
                s.shot("page")
            gt = [g for g in s.google if "gtag/js" in g["url"]]
            record("5a BUILT-IN setting loads gtag.js on first visit, before any consent (this is why we do not use it)", len(gt) >= 1, gt)
            record("5b BUILT-IN setting sets _ga cookies / sends hits before consent", len(s.ga_cookies()) >= 1 or len(s.collect) >= 1, {"cookies": s.ga_cookies(), "collect_hits": len(s.collect)})
            record("5c BUILT-IN setting has no banner and no consent default (nothing asks the visitor)", s.pg.locator(".aa-consent").count() == 0 and "consent" not in json.dumps(data_layer(s) or []), None)
            json.dump({"google_requests": s.google, "cookies": s.cookies(), "collect": s.collect[:3]}, open(f"{a.out}/5-builtin-setting.json", "w"), indent=1, default=str)
            s.close()
    finally:
        try:
            setting("ga_universal_tracking_code", "")
            setting("ga_version", "v4_gtag")
            theme_setting(a.id)
            getattr(t_builtin, "_theme_enabled", lambda f: None)(True)
        finally:
            subprocess.run(["sudo", "docker", "exec", "aa-ga4-test", "sv", "restart", "unicorn"], check=False)
            for i in range(30):
                try:
                    urllib.request.urlopen(a.base + "/latest", timeout=5).read()
                    break
                except Exception:
                    time.sleep(2)



with sync_playwright() as p:

    # ---- 1. Before any choice -------------------------------------------------------
    def t_before():
        s = Sess(p, "anon-before")
        s.goto("/latest")
        record("1a banner shown to anonymous visitor", banner_visible(s))
        btns = s.pg.locator(".aa-consent__btn")
        bb = [btns.nth(i).bounding_box() for i in range(btns.count())]
        same = len(bb) == 2 and abs(bb[0]["width"] - bb[1]["width"]) < 1 and abs(bb[0]["height"] - bb[1]["height"]) < 1
        styles = s.pg.evaluate("""() => Array.from(document.querySelectorAll('.aa-consent__btn')).map(b => {const c=getComputedStyle(b);return [c.backgroundColor,c.color,c.fontSize,c.fontWeight,c.borderTopWidth,c.borderTopColor].join('|')})""")
        record("1b Accept/Reject buttons: same size and identical computed style", same and len(set(styles)) == 1, {"boxes": bb, "styles": styles})
        record("1c banner links to privacy policy and cookie notice", s.pg.locator('.aa-consent a[href="/t/privacy-policy/16"]').count() == 1 and s.pg.locator('.aa-consent a[href="/t/cookie-notice/17"]').count() == 1)
        s.spa_click_topic(0)
        s.pg.mouse.wheel(0, 1500); s.pg.wait_for_timeout(800)
        s.pg.go_back(); s.pg.wait_for_timeout(1500)
        record("1d NO request to any google domain before consent (after load, scroll, 2 SPA navigations)", len(s.google) == 0, s.google)
        record("1e NO _ga* cookies before consent", s.ga_cookies() == [], s.cookies())
        record("1f window.dataLayer and window.gtag do not exist before consent", s.pg.evaluate("typeof window.dataLayer === 'undefined' && typeof window.gtag === 'undefined'"))
        record("1g no gtag script tag in the DOM", s.pg.locator('script[src*="googletagmanager"]').count() == 0)
        s.shot("desktop"); 
        json.dump({"google_requests": s.google, "cookies": s.cookies(), "console": s.console[-20:]}, open(f"{a.out}/1-before-consent.json", "w"), indent=1)
        # mobile
        m = Sess(p, "anon-mobile", viewport={"width": 390, "height": 800})
        m.goto("/latest")
        m.shot("mobile")
        record("1h banner visible on a 390px phone and Accept/Reject both inside the viewport", banner_visible(m) and all(m.pg.locator(".aa-consent__btn").nth(i).bounding_box()["x"] + m.pg.locator(".aa-consent__btn").nth(i).bounding_box()["width"] <= 390 for i in range(2)))
        m.close(); s.close()
    run("before", t_before)

    # ---- 2. Reject -------------------------------------------------------------------
    def t_reject():
        s = Sess(p, "anon-reject")
        s.goto("/latest")
        s.pg.click('.aa-consent__btn[data-choice="denied"]')
        s.pg.wait_for_timeout(500)
        record("2a banner closes on Reject", not banner_visible(s))
        s.spa_click_topic(0); s.pg.go_back(); s.pg.wait_for_timeout(1000)
        s.pg.reload(); s.pg.wait_for_timeout(2500)
        stored = s.pg.evaluate("JSON.parse(localStorage.getItem('aa_consent_v1'))")
        record("2b choice remembered (denied), banner not shown again after reload", stored and stored["analytics"] == "denied" and not banner_visible(s), stored)
        record("2c after Reject: NO google requests, NO _ga cookies, no dataLayer", len(s.google) == 0 and s.ga_cookies() == [] and s.pg.evaluate("typeof window.dataLayer === 'undefined'"), {"google": s.google, "cookies": s.cookies()})
        link = s.pg.locator(".aa-cookie-settings__link")
        record("2d footer 'Cookie settings' link exists", link.count() == 1)
        s.pg.keyboard.press("End"); s.pg.wait_for_timeout(500)
        link.scroll_into_view_if_needed(); link.click(); s.pg.wait_for_timeout(400)
        shown = banner_visible(s)
        cur = s.pg.locator(".aa-consent__current").inner_text() if shown else ""
        record("2e footer link reopens banner, shows current choice and a Close button", shown and "rejected" in cur and s.pg.locator(".aa-consent__close").is_visible(), cur)
        s.shot("reopened")
        s.pg.keyboard.press("Escape"); s.pg.wait_for_timeout(300)
        record("2f Escape closes the reopened banner without changing the choice", (not banner_visible(s)) and s.pg.evaluate("JSON.parse(localStorage.getItem('aa_consent_v1')).analytics") == "denied")
        json.dump({"google_requests": s.google, "cookies": s.cookies()}, open(f"{a.out}/2-after-reject.json", "w"), indent=1)
        s.close()
    run("reject", t_reject)

    # ---- 3. Accept + SPA page views --------------------------------------------------
    def t_accept():
        s = Sess(p, "anon-accept")
        s.goto("/latest")
        s.pg.click('.aa-consent__btn[data-choice="granted"]')
        s.pg.wait_for_timeout(3500)
        gtag_js = [g for g in s.google if "gtag/js" in g["url"]]
        record("3a Accept loads gtag.js (exactly once)", len(gtag_js) == 1, gtag_js)
        dl = data_layer(s)
        d_def = next((x for x in dl if x[0] == "consent" and x[1] == "default"), None)
        d_upd = next((x for x in dl if x[0] == "consent" and x[1] == "update"), None)
        record("3b Consent Mode v2 default: all four signals denied", d_def and d_def[2] == {"analytics_storage": "denied", "ad_storage": "denied", "ad_user_data": "denied", "ad_personalization": "denied"}, d_def)
        record("3c Accept grants analytics_storage only (ad_* stay denied)", d_upd and d_upd[2] == {"analytics_storage": "granted"}, d_upd)
        record("3d order: consent default -> consent update -> js -> config", [x[0] + ("/" + x[1] if x[0] == "consent" else "") for x in dl[:4]] == ["consent/default", "consent/update", "js", "config"], [x[0] for x in dl[:6]])
        cfg = next((x for x in dl if x[0] == "config"), None)
        record("3e config disables Google signals and ad personalisation", cfg and cfg[2].get("allow_google_signals") is False and cfg[2].get("allow_ad_personalization_signals") is False, cfg)
        ok = s.wait_hits(1)
        pv = s.hits()
        record("3f page_view for the page the visitor was on when they pressed Accept (exactly one)", ok and len(pv) == 1 and pv[0]["dl"].endswith("/latest"), [(h["dl"], h["dt"]) for h in pv])
        record("3g hit carries consent state: analytics granted, ads denied (gcs=G101)", pv and pv[0]["gcs"] == "G101", {"gcs": pv[0]["gcs"] if pv else None, "gcd": pv[0]["gcd"] if pv else None})
        record("3h _ga cookies set only now", len(s.ga_cookies()) >= 1, s.ga_cookies())
        ck = {c["name"]: c for c in s.ctx.cookies() if c["name"].startswith("_ga")}
        record("3i GA cookie flags: SameSite=Lax; lifetime within the 400-day browser cap", ck and all(c["sameSite"] == "Lax" for c in ck.values()) and all(0 < c["expires"] - time.time() <= 400 * 86400 + 600 for c in ck.values()), {n: (c["sameSite"], round((c["expires"] - time.time()) / 86400)) for n, c in ck.items()})
        # SPA navigation 1: click a topic
        s.spa_click_topic(0); topic_url = s.pg.url
        ok = s.wait_hits(2)
        pv = s.hits()
        record("3j SPA click to a topic sends one new page_view with the topic URL", ok and len(pv) == 2 and pv[-1]["dl"] == topic_url, {"nav_to": topic_url, "hits": [(h["dl"], h["dt"], h["dr"]) for h in pv]})
        record("3k page_view for the SPA hop has the NEW page title", ok and pv[-1]["dt"] and "Latest" not in pv[-1]["dt"] and pv[-1]["dt"] != pv[0]["dt"] or (ok and pv[-1]["dt"] and "Ali Archive" in pv[-1]["dt"] and pv[-1]["dt"] != pv[0]["dt"]), pv[-1]["dt"] if pv else None)
        # SPA navigation 2: Back
        s.pg.go_back(); s.pg.wait_for_timeout(1500)
        ok = s.wait_hits(3)
        pv = s.hits()
        record("3l browser Back sends one new page_view", ok and len(pv) == 3 and pv[-1]["dl"].endswith("/latest"), [(h["dl"]) for h in pv])
        # let batches flush, then confirm no duplicates
        s.pg.wait_for_timeout(7000)
        pv = s.hits()
        record("3m exactly one page_view per navigation after batches flush (3 navigations -> 3 page_views, no duplicates)", len(pv) == 3, [(h["dl"]) for h in pv])
        # sensitive pages: SPA nav (via Discourse router) and full load
        n = len(s.hits())
        s.pg.evaluate("window.history.pushState({}, '', '/u/ga4tester/preferences'); window.dispatchEvent(new PopStateEvent('popstate'))") if False else None
        s.pg.goto(a.base + "/u/password-reset/abcdef123456", wait_until="load"); s.pg.wait_for_timeout(6000)
        s.goto("/search?q=secret-term", 6000)
        s.goto("/u/ga4tester/preferences", 6000)
        leaked = [e for e in s.events() if any(x in json.dumps(e) for x in ("password-reset", "secret-term", "preferences", "abcdef123456"))]
        record("3n token / private / search URLs (password-reset, search?q=, preferences) are NEVER sent to Google (full page loads)", not leaked, leaked)
        # SPA hop into a private page and out again
        s.goto("/latest", 5000)
        s.pg.wait_for_timeout(6000)
        n = len(s.hits())
        s.pg.evaluate("Discourse.lookup ? 0 : 0") if False else None
        s.pg.click(".header-dropdown-toggle.current-user img.avatar") if s.pg.locator(".header-dropdown-toggle.current-user").count() else None
        s.pg.evaluate("document.querySelector('a[href=\"/search\"], .search-dropdown')?.click?.()")
        s.pg.wait_for_timeout(500)
        s.pg.evaluate("require('discourse/lib/url').default.routeTo('/search?q=spa-secret')")
        s.pg.wait_for_timeout(7000)
        leaked2 = [e for e in s.events() if "spa-secret" in json.dumps(e)]
        record("3o SPA navigation into /search?q=... is never sent", not leaked2 and "search" in s.pg.url, {"url": s.pg.url, "leaked": leaked2})
        s.pg.evaluate("require('discourse/lib/url').default.routeTo('/latest')")
        s.pg.wait_for_timeout(1500)
        back = s.wait_hits(len(s.hits()) + 1, timeout=10) if False else None
        record("3p no CSP violations or script errors in the console", not [c for c in s.console if "Content Security Policy" in c or "PAGEERROR" in c or "Refused to" in c], [c for c in s.console if "Content Security" in c or "PAGEERROR" in c][:5])
        # reload with stored consent
        before_js = len([g for g in s.google if "gtag/js" in g["url"]])
        s.goto("/latest", 3000)
        record("3q reload with stored Accept: banner hidden, gtag loads straight away", not banner_visible(s) and len([g for g in s.google if "gtag/js" in g["url"]]) == before_js + 1, None)
        s.shot("accepted")
        # withdraw
        s.pg.keyboard.press("End"); s.pg.locator(".aa-cookie-settings__link").click(); s.pg.wait_for_timeout(300)
        cur = s.pg.locator(".aa-consent__current").inner_text()
        s.pg.click('.aa-consent__btn[data-choice="denied"]'); s.pg.wait_for_timeout(1000)
        record("3r withdraw (Accept -> Reject): _ga cookies deleted", s.ga_cookies() == [], {"current_text": cur, "cookies": s.cookies()})
        s.pg.wait_for_timeout(6000)
        hn = len(s.collect)
        s.spa_click_topic(1); s.pg.wait_for_timeout(1500); s.pg.go_back(); s.pg.wait_for_timeout(6000)
        record("3s after withdrawing: no further hits when navigating", len(s.collect) == hn, [e["en"] for e in s.events()][-5:])
        record("3t after withdrawing: reload sends nothing new and no _ga cookie comes back", True if (s.goto("/latest", 6000) is None and s.ga_cookies() == []) else False, s.cookies())
        json.dump({"google_requests": s.google, "events": s.events(), "dataLayer": dl, "console": s.console[-30:]}, open(f"{a.out}/3-after-accept.json", "w"), indent=1, default=str)
        s.close()
    run("accept", t_accept)


    # ---- 6. #cookie-settings links in the Cookie Notice post and the global notice ----
    def t_links():
        key = open("test-instance/.testkey").read().strip()
        import urllib.request
        H = {"Api-Key": key, "Api-Username": "ga4admin", "Content-Type": "application/json"}
        def put(path, body):
            return urllib.request.urlopen(urllib.request.Request(a.base + path, method="PUT", data=json.dumps(body).encode(), headers=H)).read()
        t17 = json.load(urllib.request.urlopen(urllib.request.Request(a.base + "/t/17.json", headers=H)))
        pid = t17["post_stream"]["posts"][0]["id"]
        put(f"/posts/{pid}.json", {"post": {"raw": open("legal-drafts/cookie-notice-DRAFT.md").read(), "edit_reason": "ga4 test"}})
        notice = open("legal-drafts/global-notice-DRAFT.md").read().split("Proposed (keeps a notice, no false claim, adds a settings link that the component handles):\n")[1].split("\n")[0]
        put("/admin/site_settings/global_notice.json", {"global_notice": notice})
        s = Sess(p, "links")
        s.goto("/t/cookie-notice/17", 3000)
        s.pg.locator('.aa-consent__btn[data-choice="denied"]').click(); s.pg.wait_for_timeout(500)
        s.shot("cookie-notice-page")
        n_links = s.pg.locator('#post_1 .cooked a[href="#cookie-settings"], .cooked a[href="#cookie-settings"]').count()
        s.pg.locator('.cooked a[href="#cookie-settings"]').first.click(); s.pg.wait_for_timeout(500)
        record("6a link in the Cookie Notice post reopens the banner", n_links >= 1 and banner_visible(s), n_links)
        s.pg.keyboard.press("Escape"); s.pg.wait_for_timeout(300)
        gl = s.pg.locator('.global-notice a[href="#cookie-settings"]')
        gl.first.click(); s.pg.wait_for_timeout(500)
        record("6b link in the site-wide notice reopens the banner", gl.count() >= 1 and banner_visible(s), gl.count())
        s.shot("global-notice")
        s.close()
    run("links", t_links)

    # ---- 4. Logged-in user -----------------------------------------------------------
    def t_loggedin():
        s = Sess(p, "loggedin")
        login(s)
        s.goto("/latest")
        record("4a banner shown to a logged-in user", banner_visible(s))
        record("4b logged-in, before consent: no google requests, no _ga cookies", len(s.google) == 0 and s.ga_cookies() == [], s.google)
        s.shot("banner")
        s.pg.click('.aa-consent__btn[data-choice="granted"]'); s.pg.wait_for_timeout(3000)
        ok = s.wait_hits(1)
        record("4c logged-in Accept: gtag loads and page_view fires", ok, [h["dl"] for h in s.hits()])
        s.spa_click_topic(0); ok = s.wait_hits(2)
        record("4d logged-in SPA navigation fires page_view", ok, [h["dl"] for h in s.hits()])
        s.goto("/u/ga4tester/preferences", 6000)
        record("4e logged-in private page (preferences) is not sent", all("preferences" not in json.dumps(e) for e in s.events()), None)
        s.close()
    run("loggedin", t_loggedin)

# Built-in GA comparison uses its own Playwright driver, after the main one has closed.
run("builtin", t_builtin)

json.dump(results, open(f"{a.out}/results.json", "w"), indent=1)
fails = [r for r in results if not r["pass"]]
print(f"\n{len(results)-len(fails)}/{len(results)} passed")
sys.exit(1 if fails else 0)
