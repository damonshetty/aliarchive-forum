import importlib.util, os, sys, unittest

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


if __name__ == "__main__":
    unittest.main()
