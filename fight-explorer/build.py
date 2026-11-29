#!/usr/bin/env python3
"""Build the sourced fight record.

Inputs
  content/ali-fight-record.csv      the OLD record (Wikipedia-derived): used as leads only, never as a source
  fight-explorer/data/evidence.json per-field citations from primary/contemporary sources
  fight-explorer/data/sources.json  the sources
Outputs
  fight-explorer/data/fights.json   every fight, every field with value, status and citations (served by the API)
  theme/assets/explorerdata.js      the existing explorer's data, now with a status and provenance per fight

Usage: python3 fight-explorer/build.py [--check]   (--check: fail if the outputs are out of date)
"""
import csv, json, sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
HERE = ROOT / "fight-explorer"
CORE = ["date", "opponent", "result", "method", "round", "city"]
WEIGHTS = ["ali_lb", "opponent_lb"]
OPTIONAL = ["time", "venue", "record_after"]
SHOWN = CORE + OPTIONAL + WEIGHTS
LABEL = {"date": "Date", "opponent": "Opponent", "result": "Result", "method": "Method", "round": "Round", "city": "City",
         "time": "Time", "venue": "Venue", "record_after": "Record", "ali_lb": "Ali's weight", "opponent_lb": "Opponent's weight"}


def load():
    lead = list(csv.DictReader(open(ROOT / "content/ali-fight-record.csv", encoding="utf-8")))
    weigh = {r["fight_no"]: r for r in csv.DictReader(open(ROOT / "content/weighins.csv", encoding="utf-8"))}
    ev = json.load(open(HERE / "data/evidence.json", encoding="utf-8"))["fights"]
    src = json.load(open(HERE / "data/sources.json", encoding="utf-8"))["sources"]
    return lead, weigh, ev, src


def lead_value(row, w, field):
    if field == "ali_lb":
        return float(w["ali_lb"]) if w and w.get("ali_lb") else None
    if field == "opponent_lb":
        return float(w["opponent_lb"]) if w and w.get("opponent_lb") else None
    return row.get(field) or None


def num(v):
    return int(v) if isinstance(v, float) and v.is_integer() else v


WIKI_CREDIT = {
    "text": "Values marked \u201cnot yet verified\u201d, and the nickname and title notes, come from an older record adapted from "
            "the \u201cProfessional boxing record\u201d table in the Wikipedia article \u201cBoxing career of Muhammad Ali\u201d (revision 1376342853 of "
            "23 Sep 2026, the version current when it was read on 24 Oct 2026), by Wikipedia contributors. "
            "That Wikipedia text is licensed under CC BY-SA 4.0. Changes: reformatted into this table; every checked field is replaced by the value from a cited source.",
    "source_url": "https://en.wikipedia.org/w/index.php?title=Boxing_career_of_Muhammad_Ali&oldid=1376342853#Professional_boxing_record",
    "revision": 1376342853, "table": "Professional boxing record",
    "licence": "CC BY-SA 4.0", "licence_url": "https://creativecommons.org/licenses/by-sa/4.0/"}
PARTIAL_WHY = "every cited source is later (retrospective), an editorial heading or read only as an excerpt"


def qualifies(src, sid):
    """The 'verified' rule: a contemporary (or primary) source whose full text was read."""
    s = src[sid]
    return s.get("kind", "").startswith("contemporary") and s.get("read") == "full text"


def fight_record(row, w, ev, src):
    fields = {}
    for f in SHOWN:
        e = ev.get(f)
        lv = lead_value(row, w, f)
        if e is None:
            fields[f] = {"value": num(lv), "status": "unverified", "cites": [], "lead": num(lv)}
            continue
        rec = {"status": e["status"], "cites": [{"source": s, "quote": q} for s, q in e.get("cites", [])], "lead": num(lv)}
        if e.get("differs"):
            rec["differs"] = [{"source": s, "quote": q} for s, q in e["differs"]]
        if e.get("convention"):
            rec["convention"] = True
        if e["status"] == "disputed":
            rec["value"] = None
            rec["readings"] = [{"value": r["value"], "label": r.get("label", ""), **({"lead": True} if r.get("lead") else {}),
                                "cites": [{"source": s, "quote": q} for s, q in r["cites"]]} for r in e["readings"]]
        else:
            rec["value"] = num(e["value"])
        if rec["status"] == "corrected" and lv in (None, ""):
            rec["status"] = "verified"; rec["note"] = (e.get("note", "") + " The old record had no value here.").strip()
        for k in ("note", "derived"):
            if k == "note" and rec.get("note") and not e.get("note"):
                continue
            if e.get(k):
                rec[k] = e[k]
        if rec["status"] in ("verified", "corrected") and not any(qualifies(src, c["source"]) for c in rec["cites"]):
            rec["claimed"] = rec["status"]; rec["status"] = "partial"; rec["why_partial"] = PARTIAL_WHY
        fields[f] = rec
    # The opponent counts as verified when a cited quote for this fight names him (surname match).
    if fields["opponent"]["status"] == "unverified":
        surname = row["opponent"].split()[-1].lower()
        for f in SHOWN:
            for c in fields[f]["cites"] + [c for r in fields[f].get("readings", []) for c in r["cites"]]:
                if surname in c["quote"].lower():
                    fields["opponent"] = {"value": row["opponent"], "status": "verified", "cites": [c], "lead": row["opponent"],
                                          "derived": "a quote cited for this fight names him"}
                    if not qualifies(src, c["source"]):
                        fields["opponent"].update(claimed="verified", status="partial", why_partial=PARTIAL_WHY)
                    break
            if fields["opponent"]["status"] == "verified":
                break
    st = [fields[f]["status"] for f in CORE + WEIGHTS]
    if any(s == "disputed" for s in (fields[f]["status"] for f in SHOWN)):
        status = "disputed"
    elif all(s in ("verified", "corrected") for s in st):
        status = "verified"
    elif any(fields[f]["cites"] for f in SHOWN):
        status = "partial"
    else:
        status = "unverified"
    return {"no": int(row["no"]), "status": status, "fields": fields, "open": ev.get("_open"),
            "lead_only": {k: row[k] for k in ("fighting_as", "titles_at_stake", "nickname", "notes", "famous") if row.get(k)}}


def build():
    lead, weigh, ev, src = load()
    fights = [fight_record(r, weigh.get(r["no"]), ev.get(r["no"], {}), src) for r in lead]
    counts = {s: sum(f["status"] == s for f in fights) for s in ("verified", "partial", "disputed", "unverified")}
    field_counts = {}
    for f in fights:
        for k, v in f["fields"].items():
            field_counts.setdefault(v["status"], 0)
            field_counts[v["status"]] += 1
    data = {
        "_about": "Ali's 61 professional fights. Each field carries a status and citations to primary or contemporary sources. "
                  "verified/corrected need at least one contemporary source read in full text; a field resting only on later, "
                  "editorial or excerpt-only sources is 'partial'. 'unverified' fields show the old Wikipedia-derived record value as a lead only.",
        "credit": WIKI_CREDIT,
        "generated_from": ["content/ali-fight-record.csv (lead)", "content/weighins.csv (lead)", "fight-explorer/data/evidence.json", "fight-explorer/data/sources.json"],
        "stats": {"fights": len(fights), "by_status": counts, "fields_by_status": dict(sorted(field_counts.items()))},
        "sources": src, "fights": fights}
    return data


MONTHS = "Jan Feb Mar Apr May Jun Jul Aug Sep Oct Nov Dec".split()


def day(iso):
    y, m, d = iso.split("-")
    return f"{int(d)} {MONTHS[int(m) - 1]} {y}"


def short(src, sid):
    s = src[sid]
    d = s.get("published", "")
    return f"{s['publisher']}{', ' + d if d else ', date not seen'}"


def cite_obj(src, c):
    """What the <details> shows for one citation: who, what kind, how it was read, when it was checked, the quote and the link."""
    s = src[c["source"]]
    return {"src": short(src, c["source"]), "kind": s["kind"], "read": s["read"], "checked": day(s["checked"]), "quote": c["quote"], "url": s["url"]}


def read_tag(src, cites):
    return "; ".join(f"{short(src, c['source'])} ({src[c['source']]['kind']}; {src[c['source']]['read']}, checked {day(src[c['source']]['checked'])})" for c in cites)


def explorer_rows(data):
    """Same 11 columns the explorer already reads, plus [11] status and [12] provenance lines."""
    lead = {int(r["no"]): r for r in csv.DictReader(open(ROOT / "content/ali-fight-record.csv", encoding="utf-8"))}
    old = json.loads((lambda t: t[t.index("[["): t.rindex("]]") + 2])((ROOT / "theme/assets/explorerdata.js").read_text(encoding="utf-8")))
    old = {int(r[0]): r for r in old}
    src = data["sources"]
    rows = []
    for f in data["fights"]:
        o = old[f["no"]]; fl = f["fields"]
        val = lambda k, d: (fl[k]["value"] if fl[k]["value"] is not None else fl[k].get("lead") or d)  # disputed: show the old record, marked
        city = val("city", lead[f["no"]]["city"]); country = lead[f["no"]]["country"]
        loc = o[6] if fl["city"]["status"] in ("unverified", "verified") else f"{city}, {country}"
        prov = []
        for k in SHOWN:
            v = fl[k]
            if v["status"] == "unverified":
                continue
            cites = list(v["cites"])
            if v["status"] == "disputed":
                parts = []
                for r in v["readings"]:
                    parts.append(f"{r['value']} ({r['label']})" if r.get("lead") else f"{r['value']} ({r['label']}; {read_tag(src, r['cites'])})")
                    cites += r["cites"]
                line = f"{LABEL[k]} DISPUTED: " + " vs ".join(parts)
            else:
                if v["status"] == "partial":
                    tag = "partial, not verified (" + v["why_partial"] + ")"
                elif v.get("convention"):
                    tag = "official result (old record: " + str(v["lead"]) + ", the same facts written another way)"
                elif v["status"] == "corrected":
                    tag = "corrected (old record: " + str(v["lead"]) + ")"
                else:
                    tag = "verified"
                line = f"{LABEL[k]} {v['value']}: {tag}, " + read_tag(src, v["cites"])
            if v.get("derived"):
                line += f". Worked out from the source: {v['derived'].rstrip('.')}"
            if v.get("note"):
                line += f". Note: {v['note'].rstrip('.')}"
            for c in v.get("differs", []):
                line += f". A contemporary headline differs: \u201c{c['quote']}\u201d ({short(src, c['source'])}; {src[c['source']]['read']})"
                cites.append(c)
            prov.append({"line": line, "cites": [cite_obj(src, c) for c in cites]})
        if f["open"]:
            prov.append({"line": "Open: " + f["open"], "cites": []})
        if any(fl[k]["status"] == "unverified" for k in SHOWN):
            prov.append({"line": ("Not yet checked: " if f["status"] == "unverified" else "Other fields not yet checked: ")
                         + "shown from the older Wikipedia-derived record (CC BY-SA 4.0, see the credit below the table).", "cites": [], "lead": True})
        rows.append([str(f["no"]), val("date", o[1]), o[2], val("result", o[3]), val("method", o[4]), str(val("round", o[5])),
                     loc, o[7], val("record_after", o[8]), o[9], o[10], f["status"][0], prov])
    return rows


def main():
    data = build()
    out_json = json.dumps(data, indent=1, ensure_ascii=False) + "\n"
    js_path = ROOT / "theme/assets/explorerdata.js"
    rows = explorer_rows(data)
    out_js = json.dumps(rows, ensure_ascii=False, separators=(",", ":")) + "\n"
    if "--check" in sys.argv:
        stale = [p for p, t in ((HERE / "data/fights.json", out_json), (js_path, out_js)) if not p.exists() or p.read_text(encoding="utf-8") != t]
        print("outputs up to date" if not stale else "STALE: " + ", ".join(str(p.relative_to(ROOT)) for p in stale))
        return 1 if stale else 0
    (HERE / "data/fights.json").write_text(out_json, encoding="utf-8")
    js_path.write_text(out_js, encoding="utf-8")
    print(json.dumps(data["stats"]))
    return 0


if __name__ == "__main__":
    sys.exit(main())
