import importlib.util, os, re, sys, unittest

HERE = os.path.dirname(os.path.abspath(__file__))


def load():
    spec = importlib.util.spec_from_file_location("aat", os.path.join(HERE, "apply_alt_text.py"))
    m = importlib.util.module_from_spec(spec); spec.loader.exec_module(m); return m


class AltTextTool(unittest.TestCase):
    def test_drafts_pass_offline_checks(self):
        m = load()
        self.assertEqual(m.check_drafts(m.DRAFTS), [])
        self.assertEqual(len(m.DRAFTS), 63)

    def test_user_agent_says_bot(self):
        self.assertIn("bot", load().UA.lower())

    def test_bad_drafts_are_caught(self):
        m = load()
        bad = [{"post_id": 1, "old_alt": ["a.jpg"], "new_alt": ["a.jpg"]},
               {"post_id": 1, "old_alt": ["b.jpg"], "new_alt": [""]},
               {"post_id": 2, "old_alt": ["c.jpg"], "new_alt": ["has | pipe"]}]
        p = m.check_drafts(bad)
        self.assertTrue(any("listed twice" in x for x in p))
        self.assertTrue(any("equals old" in x for x in p))
        self.assertTrue(any("empty" in x for x in p))
        self.assertTrue(any("pipe" in x or "[ ]" in x for x in p))

    def test_offline_dry_run_uses_no_network(self):
        import subprocess
        # Any DNS lookup or connection in the child process aborts it.
        r = subprocess.run([sys.executable, "-c",
            "import socket\ndef b(*a,**k): raise SystemExit('network used')\nsocket.getaddrinfo=b\nsocket.create_connection=b\n"
            f"import runpy,sys; sys.argv=['x']; runpy.run_path({os.path.join(HERE, 'apply_alt_text.py')!r}, run_name='__main__')"],
            capture_output=True, text=True)
        self.assertEqual(r.returncode, 0, r.stdout[-300:] + r.stderr[-300:])
        self.assertIn("63 drafts OK", r.stdout)



# ---------- error paths against a fake Discourse on 127.0.0.1 (no real site, fake key) ----------
import http.server, json, shutil, tempfile, threading

FAKE_KEY = "fake-key-0123456789"


class Fake:
    """Two tiny servers: 'site' (the fake forum) and 'other' (another host that records any key it receives)."""
    def __init__(self):
        self.posts, self.script, self.puts, self.other_hits = {}, {}, [], []
        fake = self

        class Site(http.server.BaseHTTPRequestHandler):
            def log_message(self, *a): pass
            def _route(self, method):
                key = (method, self.path)
                q = fake.script.get(key)
                if q:
                    code, headers, body = q.pop(0)
                    self.send_response(code)
                    for k, v in headers.items(): self.send_header(k, v)
                    self.end_headers(); self.wfile.write(body.encode()); return
                m = re.match(r"^/posts/(\d+)\.json$", self.path)
                if not m or int(m.group(1)) not in fake.posts:
                    self.send_response(404); self.end_headers(); return
                pid = int(m.group(1))
                if method == "PUT":
                    n = int(self.headers.get("Content-Length", 0))
                    body = json.loads(self.rfile.read(n))
                    fake.puts.append((pid, body["post"]["raw"], self.headers.get("Api-Key")))
                    fake.posts[pid] = body["post"]["raw"]
                self.send_response(200); self.send_header("Content-Type", "application/json"); self.end_headers()
                self.wfile.write(json.dumps({"id": pid, "raw": fake.posts[pid]}).encode())
            def do_GET(self): self._route("GET")
            def do_PUT(self): self._route("PUT")

        class Other(http.server.BaseHTTPRequestHandler):
            def log_message(self, *a): pass
            def do_GET(self):
                fake.other_hits.append(self.headers.get("Api-Key"))
                self.send_response(200); self.send_header("Content-Type", "application/json"); self.end_headers()
                self.wfile.write(b'{"raw": "from the other host"}')
            do_PUT = do_GET

        self.site = http.server.ThreadingHTTPServer(("127.0.0.1", 0), Site)
        self.other = http.server.ThreadingHTTPServer(("127.0.0.1", 0), Other)
        for srv in (self.site, self.other): threading.Thread(target=srv.serve_forever, daemon=True).start()
        self.base = f"http://127.0.0.1:{self.site.server_port}"
        self.other_base = f"http://localhost:{self.other.server_port}"

    def close(self):
        for srv in (self.site, self.other): srv.shutdown(); srv.server_close()


def draft(pid, n):
    return {"post_id": pid, "topic_id": 900 + pid, "post_number": 1, "old_alt": [f"tile-{n}.jpg"], "new_alt": [f"Title card: Test {n}"]}


class AltTextErrorPaths(unittest.TestCase):
    def setUp(self):
        self.m = load(); self.f = Fake(); self.tmp = tempfile.mkdtemp(); self.lines = []; self.sleeps = []
        self.drafts = [draft(1, 1), draft(2, 2), draft(3, 3)]
        for d in self.drafts: self.f.posts[d["post_id"]] = f"Intro\n![{d['old_alt'][0]}|600x400](upload://x.jpeg)\nEnd\n"

    def tearDown(self):
        self.f.close(); shutil.rmtree(self.tmp)

    def run_mode(self, mode, drafts=None, key=FAKE_KEY):
        code = self.m.run(mode, drafts or self.drafts, self.f.base, key=key if mode != "online" else None, user="aa_admin",
                          save=self.tmp, sleep=self.sleeps.append, out=self.lines.append)
        self.assertNotIn(FAKE_KEY, "\n".join(self.lines))
        return code

    def text(self): return "\n".join(self.lines)

    def test_normal_apply_then_rollback(self):
        self.assertEqual(self.run_mode("apply"), 0)
        self.assertIn("edited 3, skipped 0, of 3", self.text())
        self.assertTrue(all("Title card: Test" in self.f.posts[p] for p in (1, 2, 3)))
        self.assertEqual(self.run_mode("rollback"), 0)
        self.assertTrue(all("tile-" in self.f.posts[p] for p in (1, 2, 3)))

    def test_zero_changes_exits_3(self):
        self.assertEqual(self.run_mode("apply"), 0)
        self.lines.clear()
        self.assertEqual(self.run_mode("apply"), 3)
        self.assertIn("NOTHING CHANGED", self.text())

    def test_404_midway_stops_with_counts(self):
        del self.f.posts[2]
        self.assertEqual(self.run_mode("apply"), 2)
        self.assertIn("STOPPED at post 2", self.text()); self.assertIn("HTTP 404", self.text())
        self.assertIn("edited 1, skipped 0, not done 2 of 3", self.text())
        self.assertEqual([p for p, _, _ in self.f.puts], [1])  # post 3 never touched

    def test_redirect_midway_stops_and_is_not_followed(self):
        self.f.script[("GET", "/posts/2.json")] = [(302, {"Location": "/u/aa_admin/preferences/profile"}, "")]
        self.assertEqual(self.run_mode("apply"), 2)
        self.assertIn("redirect refused (302", self.text()); self.assertIn("not done 2 of 3", self.text())

    def test_cross_host_redirect_never_receives_the_key(self):
        self.f.script[("GET", "/posts/1.json")] = [(302, {"Location": self.f.other_base + "/steal"}, "")]
        self.assertEqual(self.run_mode("apply"), 2)
        self.assertEqual(self.f.other_hits, [])  # not even a request without the key
        self.assertIn("redirect refused", self.text())

    def test_429_is_retried_with_retry_after(self):
        self.f.script[("GET", "/posts/2.json")] = [(429, {"Retry-After": "7"}, ""), (429, {}, "")]
        self.assertEqual(self.run_mode("apply"), 0)
        self.assertIn(7.0, self.sleeps)   # honoured Retry-After
        self.assertIn(4.0, self.sleeps)   # then backoff 2 * 2**1
        self.assertIn("edited 3", self.text())

    def test_429_wait_is_capped_and_gives_up(self):
        self.f.script[("GET", "/posts/1.json")] = [(429, {"Retry-After": "3600"}, "")] * (self.m.MAX_429_RETRIES + 1)
        self.assertEqual(self.run_mode("apply"), 2)
        self.assertLessEqual(max(self.sleeps), self.m.MAX_WAIT)
        self.assertIn("still rate-limited", self.text()); self.assertIn("not done 3 of 3", self.text())

    def test_non_json_answer_stops(self):
        self.f.script[("GET", "/posts/1.json")] = [(200, {"Content-Type": "text/html"}, "<html>profile</html>")]
        self.assertEqual(self.run_mode("apply"), 2)
        self.assertIn("not a post JSON", self.text())

    def test_online_uses_json_api_without_key_and_fails_loudly_when_all_skipped(self):
        self.assertEqual(self.run_mode("online"), 0)
        self.assertIn("still to do 3", self.text())
        self.assertEqual(self.f.puts, [])
        for p in (1, 2, 3): self.f.posts[p] = "Intro\nno image here\n"
        self.lines.clear()
        self.assertEqual(self.run_mode("online"), 3)
        self.assertIn("NOTHING CHANGED", self.text())

    def test_online_redirect_is_an_error(self):
        self.f.script[("GET", "/posts/1.json")] = [(301, {"Location": "/login"}, "")]
        self.assertEqual(self.run_mode("online"), 2)

    def test_apply_without_key_refuses(self):
        self.assertEqual(self.m.run("apply", self.drafts, self.f.base, key=None, save=self.tmp, sleep=self.sleeps.append, out=self.lines.append), 2)
        self.assertEqual(self.f.puts, [])


class AltTextRewriteScope(unittest.TestCase):
    D = {"old_alt": ["tile-1.jpg"], "new_alt": ["Title card: One"]}

    def test_code_and_quotes_are_untouched(self):
        m = load()
        raw = ("![tile-1.jpg|600x400](upload://a.jpeg)\n"
               "```\n![tile-1.jpg|600x400](upload://b.jpeg)\n```\n"
               "Inline `![tile-1.jpg](upload://c.jpeg)` here.\n"
               "[quote=\"someone, post:1\"]\n![tile-1.jpg](upload://d.jpeg)\n[quote]![tile-1.jpg](x)[/quote]\n![tile-1.jpg](upload://e.jpeg)\n[/quote]\n"
               "> ![tile-1.jpg](upload://f.jpeg)\n"
               "~~~~\n![tile-1.jpg](upload://g.jpeg)\n~~~~\n")
        counts = {}
        out = m.new_raw(raw, self.D, counts)
        self.assertEqual(counts["tile-1.jpg"], 1)
        self.assertTrue(out.startswith("![Title card: One|600x400](upload://a.jpeg)\n"))
        self.assertEqual(out.count("tile-1.jpg"), raw.count("tile-1.jpg") - 1)

    def test_duplicate_outside_code_stops_the_run(self):
        m = load(); f = Fake(); tmp = tempfile.mkdtemp(); lines = []
        try:
            f.posts[1] = "![tile-1.jpg](a)\n![tile-1.jpg](b)\n"
            code = m.run("apply", [draft(1, 1)], f.base, key=FAKE_KEY, save=tmp, sleep=lambda s: None, out=lines.append)
            self.assertEqual(code, 2); self.assertIn("more than once", "\n".join(lines)); self.assertEqual(f.puts, [])
        finally:
            f.close(); shutil.rmtree(tmp)

    def test_documented_rate_matches_code(self):
        m = load()
        doc = open(os.path.join(HERE, "APPLY-LIVE.md")).read()
        self.assertEqual(m.DELAY, 2.0)
        self.assertNotIn("1 per second", doc)
        self.assertIn("one call every 2 seconds", doc)


if __name__ == "__main__":
    unittest.main()
