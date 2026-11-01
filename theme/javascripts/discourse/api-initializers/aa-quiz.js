import { apiInitializer } from "discourse/lib/api";

// Interactive quizzes: [wrap=aa-quiz id=beginner]...[/wrap]. Questions built by content/quizgen.py from the record CSV + sourced site topics.
let LOGGED_IN = false;
let Q = null; // loaded on demand from theme asset "quizdata" (only on pages that use it)
const N = {"beginner": "Beginner", "clay": "The Clay Years", "seventies": "The 1970s", "rivals": "Rivals & Rematches", "expert": "Ultimate Expert"};
function el(t, a = {}, txt) { const e = document.createElement(t); for (const k in a) e.setAttribute(k, a[k]); if (txt != null) e.textContent = txt; return e; }

function build(root) {
  const id = root.dataset.id; const qs = Q[id]; if (!qs) return;
  root.innerHTML = ""; root.classList.add("aa-quiz");
  let answered = 0, score = 0;
  const head = el("div", { class: "aa-qz-head" });
  const prog = el("span", { class: "aa-qz-prog", "aria-live": "polite" });
  head.append(el("span", { class: "aa-qz-name" }, N[id] + " quiz · " + qs.length + " questions"), prog);
  const bar = el("div", { class: "aa-qz-bar" }); const fill = el("span"); bar.append(fill);
  root.append(head, bar);
  const upd = () => { prog.textContent = answered + "/" + qs.length + " answered · score " + score; fill.style.width = (100 * answered / qs.length) + "%"; };
  const result = el("div", { class: "aa-qz-result", "aria-live": "polite", hidden: "" });
  qs.forEach((q, i) => {
    const box = el("fieldset", { class: "aa-qz-q" });
    box.append(el("legend", {}, (i + 1) + ". " + q.q));
    const opts = el("div", { class: "aa-qz-opts" });
    const fb = el("div", { class: "aa-qz-fb", hidden: "" });
    q.o.forEach((o, j) => {
      const b = el("button", { type: "button", class: "aa-qz-opt" }, o);
      b.addEventListener("click", () => {
        if (box.dataset.done) return; box.dataset.done = "1"; answered++;
        const ok = j === q.a; if (ok) score++;
        opts.querySelectorAll("button").forEach((x, k) => { x.disabled = true; if (k === q.a) x.classList.add("right"); });
        if (!ok) b.classList.add("wrong");
        fb.hidden = false; fb.textContent = "";
        fb.append(el("strong", {}, ok ? "Correct! " : "Not quite. "), document.createTextNode(q.e + " "), el("a", { href: q.s }, "Source"));
        upd(); if (answered === qs.length) finish();
      });
      opts.append(b);
    });
    box.append(opts, fb); root.append(box);
  });
  const finish = () => {
    const pct = Math.round(100 * score / qs.length);
    const rank = pct === 100 ? "Undisputed champion!" : pct >= 80 ? "Heavyweight champion" : pct >= 60 ? "Contender" : pct >= 40 ? "Sparring partner" : "Back to the gym";
    const share = "I scored " + score + "/" + qs.length + " on the Ali Archive " + N[id] + " quiz: " + rank;
    result.hidden = false; result.textContent = "";
    result.append(el("div", { class: "aa-qz-score" }, score + " / " + qs.length), el("div", { class: "aa-qz-rank" }, rank));
    const sh = el("div", { class: "aa-qz-share" }, share);
    const cp = el("button", { type: "button", class: "btn btn-primary" }, "Copy my score");
    cp.addEventListener("click", () => { navigator.clipboard?.writeText(share + " " + location.href.split("?")[0]); cp.textContent = "Copied! Paste it in a reply below"; });
    const again = el("button", { type: "button", class: "btn" }, "Try again");
    again.addEventListener("click", () => { build(root); root.scrollIntoView({ behavior: "smooth" }); });
    result.append(sh, cp, again);
    if (!LOGGED_IN) {
      const j = el("div", { class: "aa-qz-join" });
      j.append(el("strong", {}, "Join to post your score"), el("p", {}, "Create a free account to share your result in the replies and compare with other fans. New accounts are approved by a moderator."));
      const su = el("a", { class: "btn btn-primary", href: "/signup" }, "Sign up");
      const li = el("a", { class: "btn", href: "/login" }, "Log in");
      j.append(su, li); result.append(j);
    }
  };
  root.append(result); upd();
}

export default apiInitializer((api) => {
  LOGGED_IN = !!api.getCurrentUser();
  let loading = null;
  const load = () => (loading ||= fetch(settings.theme_uploads.quizdata).then((r) => r.json()).then((d) => (Q = d)));
  api.decorateCookedElement((elem) => {
    const nodes = elem.querySelectorAll('[data-wrap="aa-quiz"]');
    if (nodes.length) load().then(() => nodes.forEach(build));
  }, { id: "aa-quiz" });
});
