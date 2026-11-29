import json, os, unittest
from axe_gate import gate

HERE = os.path.dirname(os.path.abspath(__file__))


class AxeGate(unittest.TestCase):
    def test_committed_after_evidence_passes(self):
        self.assertEqual(gate(json.load(open(os.path.join(HERE, "evidence/after-app/axe-results.json")))), [])

    def test_committed_before_evidence_fails(self):
        self.assertTrue(gate(json.load(open(os.path.join(HERE, "evidence/before-app/axe-results.json")))))

    def test_serious_known_rule_and_reflow_fail(self):
        r = {"p@m320": {"axe": [{"id": "region", "impact": "serious", "nodes": 1}],
                        "dom": {"scrollW": 400, "clientW": 320, "h1": ["x"], "imgsNoAlt": []}}}
        f = gate(r)
        self.assertTrue(any("serious" in x for x in f))
        self.assertTrue(any("horizontal" in x for x in f))


if __name__ == "__main__":
    unittest.main()
