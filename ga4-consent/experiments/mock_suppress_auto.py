#!/usr/bin/env python3
"""Experiment: can the ga-disable kill switch suppress GA4's automatic page_views (load + history) so that
we send ONE sanitised page_view ourselves? Nothing leaves the box (collect requests answered locally)."""
import re, sys
from urllib.parse import urlparse, parse_qs
from playwright.sync_api import sync_playwright
ID = "G-6GDQ93SPC9"
VARIANT = sys.argv[1] if len(sys.argv) > 1 else "A"
HTML = """<html><head><title>mock</title></head><body><script>
var ID='%s';
window.dataLayer=[];function gtag(){dataLayer.push(arguments)}
window['ga-disable-'+ID]=true;                      // OFF while GA boots
gtag('consent','default',{analytics_storage:'denied'});gtag('consent','update',{analytics_storage:'granted'});
gtag('js',new Date());gtag('config',ID,{send_page_view:false});
function manual(path, ref){ gtag('event','page_view',{page_location:location.origin+path, page_title:document.title, page_referrer: ref}); }
var s=document.createElement('script');s.async=true;s.src='https://www.googletagmanager.com/gtag/js?id='+ID;
s.onload=function(){
  VARIANT_ONLOAD
  var o=history.pushState; history.pushState=function(st,t,u){ window['ga-disable-'+ID]=true; var r=o.apply(this,arguments); VARIANT_AFTERPUSH return r; };
};
document.head.appendChild(s);
setTimeout(function(){history.pushState({}, '', '/search?q=SECRETWORD'); },2500);
setTimeout(function(){history.pushState({}, '', '/topic/1'); },5000);
</script></body></html>"""
V = {
 # A: flag stays true for 1.5s after load, then enable and send manual
 "A": ("setTimeout(function(){window['ga-disable-'+ID]=false; manual('/start','');},1500);",
       "setTimeout(function(){ if(!/^\\/search/.test(location.pathname)){window['ga-disable-'+ID]=false; manual(location.pathname, location.origin+'/');} },300);"),
 # B: enable immediately on load
 "B": ("window['ga-disable-'+ID]=false; manual('/start','');",
       "if(!/^\\/search/.test(location.pathname)){window['ga-disable-'+ID]=false; manual(location.pathname, location.origin+'/');}"),
}
HTML = HTML.replace("VARIANT_ONLOAD", V[VARIANT][0]).replace("VARIANT_AFTERPUSH", V[VARIANT][1]) % ID if False else (HTML % ID).replace("VARIANT_ONLOAD", V[VARIANT][0]).replace("VARIANT_AFTERPUSH", V[VARIANT][1])
collect = []
def g(route):
    u = route.request.url
    if re.match(r"https://www\.googletagmanager\.com/gtag/js\?", u): return route.continue_()
    q = {k: v[0] for k, v in parse_qs(urlparse(u).query).items()}
    collect.append((q, route.request.post_data)); route.fulfill(status=204, body="")
with sync_playwright() as p:
    b = p.chromium.launch(executable_path="/usr/bin/google-chrome", args=["--no-sandbox"]); c = b.new_context(); pg = c.new_page()
    c.route(re.compile("google"), g)
    c.route("https://mock.aliarchive.test/**", lambda r: r.fulfill(status=200, content_type="text/html", body=HTML))
    pg.goto("https://mock.aliarchive.test/start"); pg.wait_for_timeout(11000)
    print("VARIANT", VARIANT)
    for q, post in collect:
        print("REQ en=%s dl=%s dr=%s" % (q.get("en"), q.get("dl"), q.get("dr")))
        for line in (post or "").split("\r\n"):
            if line: e = {k: v[0] for k, v in parse_qs(line).items()}; print("   POST", e.get("en"), e.get("dl"), e.get("dr"))
    b.close()
