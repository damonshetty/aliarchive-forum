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
        hard, rows, soft = rb.check(results, budget)
        # Only the deterministic limit (third-party host) is a hard failure; the score and LCP are soft warnings.
        self.assertEqual(len(hard), 1)
        self.assertIn("third_party_hosts", hard[0])
        self.assertEqual(len(soft), 2)

    def test_soft_metrics_never_fail_and_slow_runner_pages_are_not_counted(self):
        slow = rb.summarise(report(perf=0.4, lcp=9000), "x")
        slow["runner_slow"] = True
        fast = rb.summarise(report(perf=0.4, lcp=9000), "x")
        budget = {"pages": {"a/mobile": {"performance": 60, "lcp_ms": 4000, "theme_bytes": 35000}}}
        hard, rows, soft = rb.check({"a/mobile": slow}, budget)
        self.assertEqual((hard, soft), ([], []))
        self.assertTrue(any("slow runner" in r[4] for r in rows))
        hard, rows, soft = rb.check({"a/mobile": fast}, budget)
        self.assertEqual((hard, len(soft)), ([], 2))

    def test_theme_bytes_over_limit_is_a_hard_failure(self):
        big = rb.summarise(report(urls=["https://aliarchive.org/theme-javascripts/a.js"]), "aliarchive.org")
        big["theme_bytes"] = 99999
        hard, _, _ = rb.check({"a/mobile": big}, {"pages": {"a/mobile": {"theme_bytes": 35000}}})
        self.assertEqual(len(hard), 1)

    def test_slow_runs_are_discarded_when_enough_healthy_runs_exist(self):
        mk = lambda perf, bench: dict(rb.summarise(report(perf=perf), "x"), benchmark_index=bench)
        per = [mk(0.5, 1800), mk(0.7, 3000), mk(0.7, 2900), mk(0.72, 3100), mk(0.71, 2700), mk(0.69, 3300)]
        kept, slow = rb.pick_runs(per, 5)
        self.assertFalse(slow)
        self.assertEqual(len(kept), 5)
        self.assertTrue(all(r["benchmark_index"] >= rb.SLOW_BENCHMARK for r in kept))

    def test_runner_is_marked_slow_when_healthy_runs_run_out(self):
        mk = lambda perf, bench: dict(rb.summarise(report(perf=perf), "x"), benchmark_index=bench)
        per = [mk(0.5, 1800), mk(0.55, 1900), mk(0.6, 2000), mk(0.7, 3000), mk(0.7, 2400)]
        kept, slow = rb.pick_runs(per, 5)
        self.assertTrue(slow)
        self.assertEqual(len(kept), 5)

    def test_budget_file_covers_every_page(self):
        budget = json.loads((Path(rb.HERE) / "budget.json").read_text())
        for name in rb.PAGES:
            for form in rb.FORMS:
                self.assertIn(f"{name}/{form}", budget["pages"])


class TrendAlert(unittest.TestCase):
    def test_one_bad_scheduled_run_is_not_an_alert(self):
        import trend_alert as t
        alert, why = t.decide({"soft_breaches": ["home/desktop performance=61 limit 60"], "hard_fails": []}, {"soft_breaches": [], "hard_fails": []})
        self.assertFalse(alert, why)

    def test_two_consecutive_bad_scheduled_runs_alert(self):
        import trend_alert as t
        bad = {"soft_breaches": ["home/desktop performance=55 limit 60"], "hard_fails": []}
        self.assertTrue(t.decide(bad, bad)[0])

    def test_first_ever_run_never_alerts_on_soft(self):
        import trend_alert as t
        self.assertFalse(t.decide({"soft_breaches": ["x"], "hard_fails": []}, None)[0])

    def test_a_deterministic_failure_alerts_at_once(self):
        import trend_alert as t
        self.assertTrue(t.decide({"soft_breaches": [], "hard_fails": ["home/mobile third_party_hosts=1"]}, None)[0])

    def test_clean_run_is_ok(self):
        import trend_alert as t
        self.assertFalse(t.decide({"soft_breaches": [], "hard_fails": []}, {"soft_breaches": ["x"], "hard_fails": []})[0])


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
