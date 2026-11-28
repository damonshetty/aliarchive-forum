#!/usr/bin/env python3
"""Experiment: does GA4 enhanced measurement honour gtag('set', {page_referrer}) on automatic history page_views?
Uses a fake page served by Playwright; every Google collect request is answered locally (nothing leaves the box)."""
import json, re, sys
from urllib.parse import urlparse, parse_qs
from playwright.sync_api import sync_playwright
ID = "G-6GDQ93SPC9"
HTML = """<html><head><title>mock</title></head><body><script>
window.dataLayer=[];function gtag(){dataLayer.push(arguments)}
gtag('consent','default',{analytics_storage:'denied'});gtag('consent','update',{analytics_storage:'granted'});
gtag('js',new Date());gtag('config','%s',{send_page_view:false});
var s=document.createElement('script');s.async=true;s.src='https://www.googletagmanager.com/gtag/js?id=%s';document.head.appendChild(s);
setTimeout(function(){history.pushState({}, '', '/search?q=SECRETWORD');},2000);
setTimeout(function(){gtag('set',{page_referrer:'https://mock.aliarchive.test/search'});history.pushState({}, '', '/topic/1');},4000);
setTimeout(function(){history.pushState({}, '', '/topic/2');},6000);
</script></body></html>""" % (ID, ID)
collect = []
def g(route):
    u = route.request.url
    if re.match(r"https://www\.googletagmanager\.com/gtag/js\?", u):
        return route.continue_()
    q = {k: v[0] for k, v in parse_qs(urlparse(u).query).items()}
    collect.append((q, route.request.post_data)); route.fulfill(status=204, body="")
with sync_playwright() as p:
    b = p.chromium.launch(executable_path="/usr/bin/google-chrome", args=["--no-sandbox"]); c = b.new_context(); pg = c.new_page()
    c.route(re.compile("google"), g)
    c.route("https://mock.aliarchive.test/**", lambda r: r.fulfill(status=200, content_type="text/html", body=HTML))
    pg.goto("https://mock.aliarchive.test/start"); pg.wait_for_timeout(11000)
    for q, post in collect:
        print("REQ en=%s dl=%s dr=%s" % (q.get("en"), q.get("dl"), q.get("dr")))
        for line in (post or "").split("\r\n"):
            if line: e = {k: v[0] for k, v in parse_qs(line).items()}; print("   POST", e.get("en"), e.get("dl"), e.get("dr"))
    b.close()
