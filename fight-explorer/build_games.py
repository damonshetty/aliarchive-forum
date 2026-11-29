#!/usr/bin/env python3
"""Games data from the SOURCED record only.

theme/assets/gamesdata.js keeps its three parts:
  q  quotes from fight-explorer/data/quotes.json (each carries its own source; no aggregator pages; said 2 = disputed)
  f  fights the games may use: only fights whose status is "verified" in fight-explorer/data/fights.json,
     with the verified values ([no, date, opponent, result, method, rounds, city, country, record, at_stake, venue])
  w  weigh-ins: [no, ali_lb, opponent_lb] only where BOTH weights are verified/corrected and the fight has no dispute
Unverified fields are null, never the old record's value.
Usage: python3 fight-explorer/build_games.py [--check]
"""
import csv, json, sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
OK = ("verified", "corrected")


def build():
    data = json.load(open(ROOT / "fight-explorer/data/fights.json", encoding="utf-8"))
    lead = {int(r["no"]): r for r in csv.DictReader(open(ROOT / "content/ali-fight-record.csv", encoding="utf-8"))}
    quotes = json.load(open(ROOT / "fight-explorer/data/quotes.json", encoding="utf-8"))["q"]
    f_rows, w_rows = [], []
    for fight in data["fights"]:
        fl = fight["fields"]; no = fight["no"]
        v = lambda k: fl[k]["value"] if fl[k]["status"] in OK else None
        if fight["status"] == "verified":
            rnd = v("round"); rounds = int(str(rnd).split("/")[0]) if rnd else None
            f_rows.append([no, v("date"), v("opponent"), v("result"), v("method"), rounds, v("city"),
                           lead[no]["country"] if v("city") else None, v("record_after"), None, v("venue")])
        if fight["status"] != "disputed" and all(fl[k]["status"] in OK for k in ("ali_lb", "opponent_lb")) and fight["status"] == "verified":
            w_rows.append([no, fl["ali_lb"]["value"], fl["opponent_lb"]["value"]])
    return {"f": f_rows, "q": quotes, "w": w_rows}


def main():
    out = json.dumps(build(), ensure_ascii=False, separators=(",", ":")) + "\n"
    p = ROOT / "theme/assets/gamesdata.js"
    if "--check" in sys.argv:
        ok = p.read_text(encoding="utf-8") == out
        print("gamesdata up to date" if ok else "STALE: theme/assets/gamesdata.js"); return 0 if ok else 1
    p.write_text(out, encoding="utf-8")
    d = json.loads(out); print(f"games: {len(d['f'])} verified fights, {len(d['w'])} verified weigh-ins, {len(d['q'])} quotes")
    return 0


if __name__ == "__main__":
    sys.exit(main())
