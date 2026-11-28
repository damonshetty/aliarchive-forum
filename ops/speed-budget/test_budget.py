import json, unittest
from pathlib import Path
import run_budget as rb


def report(perf=0.9, lcp=1000, urls=()):
    return {
        "categories": {k: {"score": perf} for k in ["performance", "accessibility", "best-practices", "seo"]},
        "audits": {
            "largest-contentful-paint": {"numericValue": lcp}, "first-contentful-paint": {"numericValue": 500},
            "total-blocking-time": {"numericValue": 100}, "cumulative-layout-shift": {"numericValue": 0.01},
            "total-byte-weight": {"numericValue": 1000},
            "network-requests": {"details": {"items": [{"url": u, "transferSize": 100} for u in urls]}},
        },
    }


class BudgetTests(unittest.TestCase):
    def test_theme_and_third_party_detection(self):
        s = rb.summarise(report(urls=[
            "https://aliarchive.org/theme-javascripts/abc.js", "https://aliarchive.org/stylesheets/common_theme_2_x.css",
            "https://aliarchive.org/assets/app.js", "https://www.googletagmanager.com/gtag/js"]), "aliarchive.org")
        self.assertEqual(s["theme_requests"], 2)
        self.assertEqual(s["theme_bytes"], 200)
        self.assertEqual(s["third_party_hosts"], ["www.googletagmanager.com"])

    def test_median_is_robust_to_one_bad_run(self):
        runs = [rb.summarise(report(lcp=v), "x") for v in (900, 1000, 9000)]
        self.assertEqual(rb.median_of(runs)["lcp_ms"], 1000)

    def test_check_flags_regressions(self):
        results = {"home/mobile": rb.summarise(report(perf=0.5, lcp=5000, urls=["https://evil.example/x.js"]), "aliarchive.org")}
        budget = {"pages": {"home/mobile": {"performance": 60, "lcp_ms": 4000, "third_party_hosts": 0}}}
        fails, rows = rb.check(results, budget)
        self.assertEqual(len(fails), 3)

    def test_budget_file_covers_every_page(self):
        budget = json.loads((Path(rb.HERE) / "budget.json").read_text())
        for name in rb.PAGES:
            for form in rb.FORMS:
                self.assertIn(f"{name}/{form}", budget["pages"])


class ScssComments(unittest.TestCase):
    def test_comments_do_not_count_but_code_does(self):
        import theme_size_check as t
        src = "/* note\n long */\n.a { color: red; }\n  // line note\n.b { background: url(//x.org/i.png); }\n"
        out = t.strip_scss_comments(src)
        self.assertNotIn("note", out)
        self.assertIn(".a { color: red; }", out)
        self.assertIn("url(//x.org/i.png)", out)


if __name__ == "__main__":
    unittest.main()
