import { apiInitializer } from "discourse/lib/api";

// Ali Archive games: [wrap=aa-game id=fotd|hilo|who][/wrap]. Data in theme asset "gamesdata" (record CSV + verified/misattributed quotes),
// fetched only when a game is on the page. Device-only storage (best score + streak), no other network calls. Sound off by default.
let D = null;
function el(t, a = {}, ...kids) { const e = document.createElement(t); for (const k in a) { if (k === "on") for (const ev in a.on) e.addEventListener(ev, a.on[ev]); else e.setAttribute(k, a[k]); } for (const c of kids) if (c != null) e.append(c); return e; }
const store = (k) => { try { return JSON.parse(localStorage.getItem("aa-g-" + k)) || {}; } catch { return {}; } };
const save = (k, v) => { try { localStorage.setItem("aa-g-" + k, JSON.stringify(v)); } catch {} };
let actx = null, sound = false;
function beep(ok) { if (!sound) return; try { actx ||= new (window.AudioContext || window.webkitAudioContext)(); const o = actx.createOscillator(), g = actx.createGain(); o.frequency.value = ok ? 660 : 180; g.gain.value = .08; o.connect(g); g.connect(actx.destination); o.start(); g.gain.exponentialRampToValueAtTime(.0001, actx.currentTime + .25); o.stop(actx.currentTime + .26); } catch {} }
function soundBtn() { const b = el("button", { type: "button", class: "aa-g-ib", "aria-pressed": "false", "aria-label": "Sound off. Turn sound on" }, "🔇"); b.addEventListener("click", () => { sound = !sound; b.textContent = sound ? "🔊" : "🔇"; b.setAttribute("aria-pressed", String(sound)); b.setAttribute("aria-label", sound ? "Sound on. Turn sound off" : "Sound off. Turn sound on"); }); return b; }
function shell(root, title, rules, start) {
  root.innerHTML = ""; root.classList.add("aa-game");
  const head = el("div", { class: "aa-g-head" }, el("h3", {}, title), soundBtn());
  const body = el("div", { class: "aa-g-body", "aria-live": "polite" });
  const intro = el("div", { class: "aa-g-intro" }, el("strong", {}, "How to play"), el("ul", {}, ...rules.map((r) => el("li", {}, r))),
    el("button", { type: "button", class: "btn btn-primary aa-g-go", on: { click: () => { intro.remove(); start(body); } } }, "Play"));
  root.append(head, intro, body);
}
function shareBtn(text) {
  const b = el("button", { type: "button", class: "btn btn-primary" }, "Copy result");
  b.addEventListener("click", () => { navigator.clipboard?.writeText(text); b.textContent = "Copied! Paste it in a reply below"; });
  return b;
}
const shuffle = (a, r = Math.random) => { a = a.slice(); for (let i = a.length - 1; i > 0; i--) { const j = Math.floor(r() * (i + 1)); [a[i], a[j]] = [a[j], a[i]]; } return a; };
const year = (f) => f[1].slice(-4);
const ROUNDS = (f) => f[5] + (f[5] === 1 ? " round" : " rounds");

// ---------- 1. Fight of the Day ----------
function ukDay() { const p = new Intl.DateTimeFormat("en-GB", { timeZone: "Europe/London", year: "numeric", month: "2-digit", day: "2-digit" }).formatToParts(new Date()); const g = (t) => +p.find((x) => x.type === t).value; return Math.round((Date.UTC(g("year"), g("month") - 1, g("day")) - Date.UTC(2026, 9, 26)) / 864e5); }
function fotd(root) {
  shell(root, "Ali Fight of the Day", ["One fight from Ali's 61 pro bouts, the same for everyone each UK day.", "You start with one clue. Pick the opponent from the eight names.", "Each wrong guess reveals another clue. You have five guesses.", "Solve it on consecutive days to build your streak, then share your grid."], (body) => {
    const day = ukDay(), n = ((day % 61) + 61) % 61, F = D.f, f = F[(n * 37) % 61];
    let seed = day * 9301 + 49297; const rnd = () => ((seed = (seed * 9301 + 49297) % 233280) / 233280);
    const names = [...new Set(F.map((x) => x[2]))].filter((x) => x !== f[2]);
    const opts = shuffle([f[2], ...shuffle(names, rnd).slice(0, 7)], rnd);
    const clues = [["Year", year(f)], ["Where", f[6] + ", " + f[7]], ["Result", (f[3] === "W" ? "Ali won, " : "Ali lost, ") + f[4] + " in round " + f[5]], ["Ali's record after", f[8]], ["At stake", f[9]]];
    const S = store("fotd"); const g = S.d === day ? (S.g || []) : [];
    const cl = el("dl", { class: "aa-g-clues" }), grid = el("div", { class: "aa-g-opts" }), out = el("div", { class: "aa-g-out" });
    body.append(el("p", { class: "aa-g-sub" }, "Fight #" + (day + 1) + " · Streak " + (S.s || 0) + " · Best " + (S.b || 0)), cl, grid, out);
    const won = () => g.includes(f[2]), over = () => won() || g.length >= 5;
    function draw() {
      cl.innerHTML = ""; const shown = over() ? 5 : g.length + 1;
      clues.slice(0, shown).forEach(([k, v]) => cl.append(el("div", {}, el("dt", {}, k), el("dd", {}, v))));
      grid.innerHTML = "";
      opts.forEach((o) => { const used = g.includes(o); const b = el("button", { type: "button", class: "aa-g-opt" + (used ? (o === f[2] ? " is-ok" : " is-no") : "") + (over() && o === f[2] ? " is-ok" : "") }, o); b.disabled = used || over(); b.addEventListener("click", () => guess(o)); grid.append(b); });
      if (over()) finish();
    }
    function guess(o) {
      g.push(o); const st = store("fotd"); st.d = day; st.g = g;
      if (o === f[2]) { st.s = (st.w === day - 1 ? (st.s || 0) : 0) + 1; st.w = day; st.b = Math.max(st.b || 0, st.s); beep(true); }
      else { beep(false); if (g.length >= 5) st.s = 0; }
      save("fotd", st); draw();
    }
    function finish() {
      const st = store("fotd"), ok = won();
      const row = g.map((x) => (x === f[2] ? "🟩" : "🟥")).join("") + "⬜".repeat(5 - g.length);
      const text = "Ali Fight of the Day #" + (day + 1) + " 🥊 " + (ok ? g.length : "X") + "/5\n" + row + "\n" + location.href.split("?")[0];
      out.innerHTML = "";
      out.append(el("div", { class: "aa-g-score" }, ok ? "Solved in " + g.length : "Not today"),
        el("p", {}, f[1] + ": Ali vs " + f[2] + ", " + f[10] + ". Fight " + f[0] + " of 61."),
        el("div", { class: "aa-g-grid", "aria-label": "Your guesses" }, row),
        el("p", { class: "aa-g-sub" }, "Streak " + (st.s || 0) + " · Best " + (st.b || 0) + " · New fight tomorrow (UK time)"),
        shareBtn(text), el("a", { class: "btn", href: "/t/fight-record-explorer-filter-all-61-fights/68" }, "Look it up in the Record Explorer"));
    }
    draw();
  });
}

// ---------- 2. Higher or Lower ----------
function hilo(root) {
  shell(root, "Higher or Lower", ["Two of Ali's fights appear side by side.", "Choose a mode: which fight came first, or which went more rounds.", "Keep picking correctly to build a run. One wrong answer ends it.", "Your best run for each mode is saved on this device only."], (body) => {
    const F = D.f; let mode = null, run = 0, a, b;
    const S = store("hilo");
    const modes = el("div", { class: "aa-g-modes" },
      el("button", { type: "button", class: "btn btn-primary", on: { click: () => go("first") } }, "Which came first?"),
      el("button", { type: "button", class: "btn btn-primary", on: { click: () => go("rounds") } }, "Which went more rounds?"));
    const stage = el("div"); body.append(modes, stage);
    function pair() { for (;;) { a = F[Math.floor(Math.random() * 61)]; b = F[Math.floor(Math.random() * 61)]; if (a === b || a[2] === b[2]) continue; if (mode === "rounds" && a[5] === b[5]) continue; return; } }
    function go(m) { mode = m; run = 0; modes.hidden = true; next(); }
    function card(f, other) {
      const sub = mode === "first" ? f[4] + " · " + f[6] : year(f) + " · " + f[6];
      return el("button", { type: "button", class: "aa-g-card", on: { click: () => pick(f, other) } }, el("strong", {}, "Ali vs " + f[2]), el("span", {}, sub));
    }
    function next() {
      pair(); stage.innerHTML = "";
      stage.append(el("p", { class: "aa-g-sub" }, (mode === "first" ? "Which fight came first?" : "Which fight went more rounds?") + " Run " + run + " · Best " + (S[mode] || 0)),
        el("div", { class: "aa-g-pair" }, card(a, b), el("span", { class: "aa-g-vs", "aria-hidden": "true" }, "or"), card(b, a)));
    }
    function pick(f, o) {
      const ok = mode === "first" ? f[0] < o[0] : f[5] > o[5]; beep(ok);
      const fact = (x) => "Ali vs " + x[2] + ": " + x[1] + ", " + x[4] + ", " + ROUNDS(x) + ".";
      stage.innerHTML = "";
      stage.append(el("div", { class: "aa-g-score " + (ok ? "is-ok" : "is-no") }, ok ? "Correct" : "Wrong"), el("p", {}, fact(a)), el("p", {}, fact(b)));
      if (ok) { run++; stage.append(el("button", { type: "button", class: "btn btn-primary aa-g-go", on: { click: next } }, "Next pair")); }
      else {
        if (run > (S[mode] || 0)) { S[mode] = run; save("hilo", S); }
        const text = "Ali Archive Higher or Lower (" + (mode === "first" ? "which came first" : "more rounds") + "): run of " + run + " 🥊 " + location.href.split("?")[0];
        stage.append(el("p", { class: "aa-g-sub" }, "Run " + run + " · Best " + (S[mode] || 0)), shareBtn(text),
          el("button", { type: "button", class: "btn", on: { click: () => go(mode) } }, "Play again"),
          el("button", { type: "button", class: "btn", on: { click: () => { stage.innerHTML = ""; modes.hidden = false; } } }, "Change mode"));
      }
    }
  });
}

// ---------- 3. Who said it? ----------
function who(root) {
  shell(root, "Who said it?", ["You'll see 10 short lines that are often credited to Muhammad Ali.", "Decide whether Ali really said it, or whether it's misattributed.", "Every answer shows the evidence and a source link.", "Only lines checked in our quote research are used. Disputed ones are left out."], (body) => {
    const S = store("who"); const qs = shuffle(D.q).slice(0, 10); let i = 0, score = 0, row = "";
    function show() {
      body.innerHTML = "";
      if (i >= qs.length) {
        if (score > (S.b || 0)) { S.b = score; save("who", S); }
        const text = "Ali Archive 'Who said it?' " + score + "/10 🥊\n" + row + "\n" + location.href.split("?")[0];
        body.append(el("div", { class: "aa-g-score" }, score + " / 10"), el("div", { class: "aa-g-grid" }, row), el("p", { class: "aa-g-sub" }, "Best " + (S.b || 0)), shareBtn(text),
          el("button", { type: "button", class: "btn", on: { click: () => who(root) } }, "Play again"));
        return;
      }
      const q = qs[i];
      const fb = el("div", { class: "aa-g-out" });
      const ans = (said) => {
        const ok = said === !!q[1]; if (ok) score++; row += ok ? "🟩" : "🟥"; beep(ok);
        btns.querySelectorAll("button").forEach((b) => (b.disabled = true));
        fb.append(el("div", { class: "aa-g-score " + (ok ? "is-ok" : "is-no") }, (ok ? "Correct. " : "Not quite. ") + (q[1] ? "Ali said it." : "Not Ali.")),
          el("p", {}, q[2]), el("p", { class: "aa-g-sub" }, "Source: ", q[4] ? el("a", { href: q[4], rel: "noopener nofollow", target: "_blank" }, q[3] || "link") : q[3]),
          el("button", { type: "button", class: "btn btn-primary aa-g-go", on: { click: () => { i++; show(); } } }, i < 9 ? "Next quote" : "See score"));
      };
      const btns = el("div", { class: "aa-g-opts aa-g-two" },
        el("button", { type: "button", class: "aa-g-opt", on: { click: () => ans(true) } }, "Ali said it"),
        el("button", { type: "button", class: "aa-g-opt", on: { click: () => ans(false) } }, "Not Ali"));
      body.append(el("p", { class: "aa-g-sub" }, "Quote " + (i + 1) + " of 10 · Score " + score), el("blockquote", { class: "aa-g-quote" }, "“" + q[0] + "”"), btns, fb);
    }
    show();
  });
}

const G = { fotd, hilo, who };
export default apiInitializer((api) => {
  let loading = null;
  const load = () => (loading ||= fetch(settings.theme_uploads.gamesdata).then((r) => r.json()).then((d) => (D = d)));
  api.decorateCookedElement((elem) => {
    const nodes = elem.querySelectorAll('[data-wrap="aa-game"]');
    if (nodes.length) load().then(() => nodes.forEach((n) => G[n.dataset.id]?.(n)));
  }, { id: "aa-games" });
});
