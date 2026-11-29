import { apiInitializer } from "discourse/lib/api";

// Fight Record Explorer: renders into [wrap=aa-explorer] blocks. Data: fight-explorer/data/fights.json (built by
// fight-explorer/build.py). Each fight has a status (v verified, p partial, d disputed, u unverified = old record, lead only)
// and provenance lines naming the primary/contemporary source for every checked field: how each source was read (full text,
// excerpt or abstract), when it was checked, the quote and a link. 'Verified' needs a contemporary source read in full.
let F = null; // loaded on demand from theme asset "explorerdata" (only on pages that use it)

function el(t, a = {}, txt) { const e = document.createElement(t); for (const k in a) e.setAttribute(k, a[k]); if (txt != null) e.textContent = txt; return e; }

// CC BY-SA 4.0 credit for the values still shown from the older Wikipedia-derived record (same text as build.py WIKI_CREDIT).
const CREDIT = ["Values marked “not yet verified”, and the nickname and title notes, come from an older record adapted from the ",
  ["“Professional boxing record” table in the Wikipedia article “Boxing career of Muhammad Ali” (revision 1376342853)", "https://en.wikipedia.org/w/index.php?title=Boxing_career_of_Muhammad_Ali&oldid=1376342853#Professional_boxing_record"],
  " (the version of 23 Sep 2026, current when it was read on 24 Oct 2026), by Wikipedia contributors. That Wikipedia text is licensed under ", ["CC BY-SA 4.0", "https://creativecommons.org/licenses/by-sa/4.0/"],
  ". Changes: reformatted into this table; every checked field is replaced by the value from a cited source."];

function provItem(p) {
  const li = el("li", {}, typeof p === "string" ? p : p.line);
  (p.cites || []).forEach((c) => {
    const d = el("p", { class: "aa-ex-cite" });
    d.append(el("q", {}, c.quote), document.createTextNode(" — "));
    const a = el("a", { href: c.url, rel: "noopener nofollow" }, c.src); d.append(a);
    d.append(document.createTextNode(" (" + c.kind + "; read: " + c.read + "; checked " + c.checked + ")"));
    li.append(d);
  });
  return li;
}

function build(root) {
  root.innerHTML = "";
  root.classList.add("aa-explorer");
  const years = [...new Set(F.map((f) => f[1].slice(-4)))];
  const bar = el("div", { class: "aa-ex-bar", role: "group", "aria-label": "Filter fights" });
  const q = el("input", { type: "search", placeholder: "Search opponent, city, nickname", "aria-label": "Search fights" });
  const yr = el("select", { "aria-label": "Year" }); yr.append(el("option", { value: "" }, "All years")); years.forEach((y) => yr.append(el("option", { value: y }, y)));
  const res = el("select", { "aria-label": "Result" }); [["", "All results"], ["W", "Wins"], ["L", "Losses"]].forEach(([v, t]) => res.append(el("option", { value: v }, t)));
  const me = el("select", { "aria-label": "Method" }); [["", "All methods"], ["KO", "KO"], ["TKO", "TKO"], ["RTD", "RTD (retired)"], ["UD", "Unanimous decision"], ["SD", "Split decision"]].forEach(([v, t]) => me.append(el("option", { value: v }, t)));
  const vs = el("select", { "aria-label": "Source check" }); [["", "Any source status"], ["v", "Verified"], ["p", "Partly verified"], ["d", "Disputed"], ["u", "Not yet verified"]].forEach(([v, t]) => vs.append(el("option", { value: v }, t)));
  const ti = el("label", { class: "aa-ex-chk" }); const tc = el("input", { type: "checkbox" }); ti.append(tc, document.createTextNode(" Title fights only"));
  bar.append(q, yr, res, me, vs, ti);
  const n = (c) => F.filter((f) => f[11] === c).length;
  const cover = el("p", { class: "aa-ex-cover" }, "Source check in progress: " + n("v") + " of " + F.length + " fights fully verified from contemporary reports read in full, " + n("p") + " partly, " + n("d") + " with a disputed detail, " + n("u") + " not yet checked (shown from the older record, marked “not yet verified”).");
  const stats = el("div", { class: "aa-ex-stats", "aria-live": "polite" });
  const spark = el("div", { class: "aa-ex-strip", "aria-hidden": "true" });
  const wrap = el("div", { class: "aa-ex-tablewrap" });
  const tbl = el("table", { class: "aa-ex-table" });
  const th = el("thead"); const hr = el("tr");
  ["#", "Date", "Opponent", "Res", "Method", "Rd", "Location", "Record", "Sources"].forEach((h) => hr.append(el("th", { scope: "col" }, h)));
  th.append(hr); const tb = el("tbody"); tbl.append(th, tb); wrap.append(tbl);
  const credit = el("p", { class: "aa-ex-credit" });
  CREDIT.forEach((c) => credit.append(typeof c === "string" ? document.createTextNode(c) : el("a", { href: c[1], rel: "noopener" }, c[0])));
  root.append(cover, bar, stats, spark, wrap, credit);
  const draw = () => {
    const s = q.value.trim().toLowerCase();
    const rows = F.filter((f) => (!yr.value || f[1].endsWith(yr.value)) && (!res.value || f[3] === res.value) && (!me.value || f[4] === me.value) && (!tc.checked || f[7]) && (!vs.value || f[11] === vs.value) && (!s || [f[2], f[6], f[9]].join(" ").toLowerCase().includes(s)));
    tb.innerHTML = ""; spark.innerHTML = "";
    F.forEach((f) => { const b = el("span", { class: "aa-ex-dot " + (f[3] === "W" ? (["KO", "TKO", "RTD"].includes(f[4]) ? "ko" : "w") : "l") + (rows.includes(f) ? "" : " dim"), title: f[0] + ". " + f[2] + " (" + f[1].slice(-4) + ")" }); spark.append(b); });
    rows.forEach((f) => {
      const tr = el("tr", { class: f[3] === "L" ? "loss" : "" });
      tr.append(el("td", {}, f[0]), el("td", {}, f[1]));
      const o = el("td"); if (f[10]) { const a = el("a", { href: f[10] }, f[2]); o.append(a); } else o.textContent = f[2];
      if (f[9]) o.append(el("span", { class: "aa-ex-nick" }, f[9]));
      if (f[7]) o.append(el("span", { class: "aa-ex-title" }, f[7]));
      tr.append(o, el("td", { class: "r" }, f[3]), el("td", {}, f[4]), el("td", {}, f[5]), el("td", {}, f[6]), el("td", {}, f[8]));
      const sc = el("td", { class: "aa-ex-src" });
      const label = { v: "Verified", p: "Partly verified", d: "Disputed", u: "Not yet verified" }[f[11]] || "Not yet verified";
      if (f[12] && f[12].length) {
        const d = el("details"); d.append(el("summary", { class: "aa-ex-st " + f[11] }, label));
        const ul = el("ul"); f[12].forEach((p) => ul.append(provItem(p))); d.append(ul); sc.append(d);
      } else sc.append(el("span", { class: "aa-ex-st u" }, label));
      tr.append(sc);
      tb.append(tr);
    });
    const w = rows.filter((f) => f[3] === "W").length, ko = rows.filter((f) => f[3] === "W" && ["KO", "TKO", "RTD"].includes(f[4])).length;
    stats.textContent = rows.length + " fights shown · " + w + " wins (" + ko + " inside the distance) · " + (rows.length - w) + " losses";
  };
  [q, yr, res, me, vs, tc].forEach((c) => c.addEventListener("input", draw));
  draw();
}

export default apiInitializer((api) => {
  let loading = null;
  const load = () => (loading ||= fetch(settings.theme_uploads.explorerdata).then((r) => r.json()).then((d) => (F = d)));
  api.decorateCookedElement((elem) => {
    const nodes = elem.querySelectorAll('[data-wrap="aa-explorer"]');
    if (nodes.length) load().then(() => nodes.forEach(build));
  }, { id: "aa-explorer" });
});
