import copy, json, os, unittest
from crawler_gate import gate

HERE = os.path.dirname(os.path.abspath(__file__))
BASE = json.load(open(os.path.join(HERE, "crawler-baseline.json")))


def as_results(base):
    return {k: {"axe": [{"id": i, "impact": v["impact"], "nodes": v["nodes"]} for i, v in b["axe"].items()],
                "dom": {"h1": ["x"] if b["h1"] else [], "imgsNoAlt": ["i"] * b["imgsNoAlt"], "scrollW": 320, "clientW": 320}}
            for k, b in base["pages"].items()}


class CrawlerGate(unittest.TestCase):
    def test_baseline_itself_passes(self):
        self.assertEqual(gate(as_results(BASE), BASE), [])

    def test_static_pages_have_h1_in_baseline(self):
        for p in ("tos", "privacy", "guidelines"):
            for vp in ("desktop", "m375", "m320"):
                self.assertTrue(BASE["pages"][f"{p}@{vp}"]["h1"], p)

    def test_new_rule_more_nodes_lost_h1_and_error_fail(self):
        r = as_results(BASE)
        r["tos@desktop"]["axe"].append({"id": "color-contrast", "impact": "serious", "nodes": 1})
        r["about@desktop"]["axe"][0]["nodes"] += 5
        r["privacy@m320"]["dom"]["h1"] = []
        r["home@m375"] = {"error": "timeout"}
        f = gate(r, BASE)
        self.assertTrue(any("new axe violation color-contrast" in x for x in f))
        self.assertTrue(any("got worse" in x for x in f))
        self.assertTrue(any("lost its h1" in x for x in f))
        self.assertTrue(any("failed to load" in x for x in f))

    def test_missing_page_fails(self):
        r = as_results(BASE); r.pop("topic104@desktop")
        self.assertTrue(any("missing" in x for x in gate(r, BASE)))


if __name__ == "__main__":
    unittest.main()
