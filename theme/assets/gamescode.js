// Ali Archive games code. A theme ASSET, not theme JS: api-initializers/aa-games.js loads this file only on a page
// that has a [wrap=aa-game] block, so no other page downloads or parses it. Classic script (no imports); everything
// stays inside this function except window.AAGames.mount(nodes, dataUrl).
(function () {
"use strict";
// Ali Archive games: [wrap=aa-game id=fotd|hilo|who][/wrap]. Data in theme asset "gamesdata", built by fight-explorer/build_games.py:
// fights and weigh-ins come ONLY from fights verified against contemporary sources (fight-explorer/data/fights.json),
// so a fight game waits until enough fights are verified (MIN below) instead of falling back to unverified data. Quotes as before;
// fetched only when a game is on the page. Device-only storage (best score; no daily streaks), no other network calls. Sound off by default.
// Focus is moved to the result after each answer and to the first choice on each new question (WCAG 2.4.3).
let D = null;
function el(t, a = {}, ...kids) { const e = document.createElement(t); for (const k in a) { if (k === "on") for (const ev in a.on) e.addEventListener(ev, a.on[ev]); else e.setAttribute(k, a[k]); } for (const c of kids) if (c != null) e.append(c); return e; }
const store = (k) => { try { return JSON.parse(localStorage.getItem("aa-g-" + k)) || {}; } catch { return {}; } };
const save = (k, v) => { try { localStorage.setItem("aa-g-" + k, JSON.stringify(v)); } catch {} };
let actx = null, sound = false;
function beep(ok) { if (!sound) return; try { actx ||= new (window.AudioContext || window.webkitAudioContext)(); const o = actx.createOscillator(), g = actx.createGain(); o.frequency.value = ok ? 660 : 180; g.gain.value = .08; o.connect(g); g.connect(actx.destination); o.start(); g.gain.exponentialRampToValueAtTime(.0001, actx.currentTime + .25); o.stop(actx.currentTime + .26); } catch {} }
function soundBtn() { const b = el("button", { type: "button", class: "aa-g-ib", "aria-pressed": "false", "aria-label": "Sound off. Turn sound on" }, "🔇"); b.addEventListener("click", () => { sound = !sound; b.textContent = sound ? "🔊" : "🔇"; b.setAttribute("aria-pressed", String(sound)); b.setAttribute("aria-label", sound ? "Sound on. Turn sound off" : "Sound off. Turn sound on"); }); return b; }
// Move focus to n (a result line gets tabindex -1 so it can take focus without entering the tab order).
function focusTo(n) { if (!n) return; if (!n.matches("button,a,input,select,[tabindex]")) n.setAttribute("tabindex", "-1"); n.focus(); }
const firstChoice = (c) => c.querySelector(".aa-g-opt:not([disabled]), .aa-g-card, .aa-g-modes .btn, input, button:not([disabled])");
function shell(root, title, rules, start) {
  root.innerHTML = ""; root.classList.add("aa-game");
  const head = el("div", { class: "aa-g-head" }, el("h3", {}, title), soundBtn());
  const body = el("div", { class: "aa-g-body", "aria-live": "polite" });
  const intro = el("div", { class: "aa-g-intro" }, el("strong", {}, "How to play"), el("ul", {}, ...rules.map((r) => el("li", {}, r))),
    el("button", { type: "button", class: "btn btn-primary aa-g-go", on: { click: () => { intro.remove(); start(body); focusTo(firstChoice(body)); } } }, "Play"));
  root.append(head, intro, body);
}
function shareBtn(text) {
  const b = el("button", { type: "button", class: "btn btn-primary" }, "Copy result");
  b.addEventListener("click", () => { navigator.clipboard?.writeText(text); b.textContent = "Copied! Paste it in a reply below"; });
  return b;
}
const shuffle = (a, r = Math.random) => { a = a.slice(); for (let i = a.length - 1; i > 0; i--) { const j = Math.floor(r() * (i + 1)); [a[i], a[j]] = [a[j], a[i]]; } return a; };
// Unverified fields are null in gamesdata: every display helper has a fallback, never "null".
const year = (f) => (f[1] ? f[1].slice(-4) : "year not yet verified");
const METHOD = (f) => f[4] ?? "method not yet verified";
const PLACE = (f) => f[6] ?? "city not yet verified";
const ROUNDS = (f) => (f[5] == null ? "rounds not yet verified" : f[5] + (f[5] === 1 ? " round" : " rounds"));

// Minimum verified fights (f) or weigh-ins (w) each game needs to be worth playing.
const MIN = { fotd: ["f", 8], hilo: ["f", 6], weigh: ["w", 5], heavier: ["w", 5] };
const TITLE = { fotd: "Ali Fight of the Day", hilo: "Higher or Lower", who: "Who said it?", weigh: "Weigh-In: Guess the Weight", heavier: "Who weighed more?" };
// A paused game stays visible, under its own name, so players and screen readers can tell the panels apart (WCAG 2.4.6).
function waiting(root, id) {
  const [k, n] = MIN[id], have = D[k].length;
  root.innerHTML = ""; root.classList.add("aa-game");
  root.append(el("div", { class: "aa-g-head" }, el("h3", {}, TITLE[id] + ": coming back soon")),
    el("div", { class: "aa-g-body" }, el("p", {}, "This game only uses fights checked against reports from the time. " +
      (k === "w" ? "Weigh-ins verified so far: " : "Fights verified so far: ") + have + " (it needs " + n + ")."),
      el("a", { class: "btn", href: "/t/fight-record-explorer-filter-all-61-fights/68" }, "See the source check in the Record Explorer")));
}
const fightOf = (w) => D.f.find((f) => f[0] === w[0]);
const where = (f) => [f[10], f[6]].filter((x) => x != null).join(", ") || "venue not yet verified"; // unverified fields are null

// ---------- 1. Fight of the Day ----------
function ukDay() { const p = new Intl.DateTimeFormat("en-GB", { timeZone: "Europe/London", year: "numeric", month: "2-digit", day: "2-digit" }).formatToParts(new Date()); const g = (t) => +p.find((x) => x.type === t).value; return Math.round((Date.UTC(g("year"), g("month") - 1, g("day")) - Date.UTC(2026, 9, 26)) / 864e5); }
function fotd(root) {
  const nOpts = Math.min(8, new Set(D.f.map((x) => x[2])).size);
  shell(root, TITLE.fotd, ["One of the " + D.f.length + " fights verified so far, the same for everyone each UK day.", "You start with one clue. Pick the opponent from the " + nOpts + " names.", "Each wrong guess reveals another clue. You have five guesses.", "Share your grid when you're done. There's a new fight each day; nothing counts how many days you play."], (body) => {
    const day = ukDay(), F = D.f, n = ((day % F.length) + F.length) % F.length, f = F[(n * 37) % F.length];
    let seed = day * 9301 + 49297; const rnd = () => ((seed = (seed * 9301 + 49297) % 233280) / 233280);
    const names = [...new Set(F.map((x) => x[2]))].filter((x) => x !== f[2]);
    const opts = shuffle([f[2], ...shuffle(names, rnd).slice(0, nOpts - 1)], rnd);
    const res = f[3] == null ? null : (f[3] === "W" ? "Ali won" : "Ali lost") + (f[4] != null ? ", " + f[4] : "") + (f[5] != null ? " in round " + f[5] : "");
    const clues = [["Year", f[1] ? year(f) : null], ["Where", f[6] != null ? f[6] + (f[7] ? ", " + f[7] : "") : null], ["Result", res], ["Ali's record after", f[8]], ["Venue", f[10]]].filter((c) => c[1] != null);
    const S = store("fotd"); const g = S.d === day ? (S.g || []) : [];
    const cl = el("dl", { class: "aa-g-clues" }), grid = el("div", { class: "aa-g-opts" }), out = el("div", { class: "aa-g-out" });
    body.append(el("p", { class: "aa-g-sub" }, "Fight of the Day #" + (day + 1)), cl, grid, out);
    const won = () => g.includes(f[2]), over = () => won() || g.length >= 5;
    function draw(after) {
      cl.innerHTML = ""; const shown = over() ? 5 : g.length + 1;
      clues.slice(0, shown).forEach(([k, v]) => cl.append(el("div", {}, el("dt", {}, k), el("dd", {}, v))));
      grid.innerHTML = "";
      opts.forEach((o) => { const used = g.includes(o); const b = el("button", { type: "button", class: "aa-g-opt" + (used ? (o === f[2] ? " is-ok" : " is-no") : "") + (over() && o === f[2] ? " is-ok" : "") }, o); b.disabled = used || over(); b.addEventListener("click", () => guess(o)); grid.append(b); });
      if (over()) { finish(); if (after) focusTo(out.querySelector(".aa-g-score")); }
      else if (after) focusTo(firstChoice(grid));
    }
    function guess(o) {
      g.push(o); const st = store("fotd"); st.d = day; st.g = g;
      beep(o === f[2]);
      save("fotd", { d: st.d, g: st.g }); draw(true);
    }
    function finish() {
      const ok = won();
      const row = g.map((x) => (x === f[2] ? "🟩" : "🟥")).join("") + "⬜".repeat(5 - g.length);
      const text = "Ali Fight of the Day #" + (day + 1) + " 🥊 " + (ok ? g.length : "X") + "/5\n" + row + "\n" + location.href.split("?")[0];
      out.innerHTML = "";
      out.append(el("div", { class: "aa-g-score" }, ok ? "Solved in " + g.length : "Not today"),
        el("p", {}, (f[1] || "Date not yet verified") + ": Ali vs " + f[2] + ", " + where(f) + ". Fight " + f[0] + " of Ali's 61 pro fights."),
        el("div", { class: "aa-g-grid", "aria-label": "Your guesses" }, row),
        el("p", { class: "aa-g-sub" }, "New fight tomorrow (UK time)"),
        shareBtn(text), el("a", { class: "btn", href: "/t/fight-record-explorer-filter-all-61-fights/68" }, "Look it up in the Record Explorer"));
    }
    draw();
  });
}

// ---------- 2. Higher or Lower ----------
function hilo(root) {
  shell(root, TITLE.hilo, ["Two of Ali's fights appear side by side.", "Choose a mode: which fight came first, or which went more rounds.", "Keep picking correctly to build a run. One wrong answer ends it.", "Your best run for each mode is saved on this device only."], (body) => {
    const F = D.f; let mode = null, run = 0, a, b;
    const S = store("hilo");
    const modes = el("div", { class: "aa-g-modes" },
      el("button", { type: "button", class: "btn btn-primary", on: { click: () => go("first") } }, "Which came first?"),
      el("button", { type: "button", class: "btn btn-primary", on: { click: () => go("rounds") } }, "Which went more rounds?"));
    const stage = el("div"); body.append(modes, stage);
    // Every valid pair is listed first, so there is no retry loop: if none exists (all the same round count or opponent),
    // the mode says so instead of hanging. Rounds mode only uses fights whose round count is verified.
    function pairs() { const out = [], P = mode === "rounds" ? F.filter((f) => f[5] != null) : F; for (let i = 0; i < P.length; i++) for (let j = i + 1; j < P.length; j++) { const x = P[i], y = P[j]; if (x[2] === y[2] || (mode === "rounds" && x[5] === y[5])) continue; out.push([x, y]); } return out; }
    function pair() { const all = pairs(); if (!all.length) return false; [a, b] = shuffle(all[Math.floor(Math.random() * all.length)]); return true; }
    function go(m) { mode = m; run = 0; modes.hidden = true; next(); }
    function card(f, other) {
      const sub = mode === "first" ? METHOD(f) + " · " + PLACE(f) : year(f) + " · " + PLACE(f);
      return el("button", { type: "button", class: "aa-g-card", on: { click: () => pick(f, other) } }, el("strong", {}, "Ali vs " + f[2]), el("span", {}, sub));
    }
    function next() {
      stage.innerHTML = "";
      if (!pair()) {
        const msg = el("p", {}, "Not enough different verified fights for this mode yet.");
        stage.append(msg, el("button", { type: "button", class: "btn", on: { click: () => { stage.innerHTML = ""; modes.hidden = false; focusTo(firstChoice(modes)); } } }, "Change mode"));
        return focusTo(msg);
      }
      stage.append(el("p", { class: "aa-g-sub" }, (mode === "first" ? "Which fight came first?" : "Which fight went more rounds?") + " Run " + run + " · Best " + (S[mode] || 0)),
        el("div", { class: "aa-g-pair" }, card(a, b), el("span", { class: "aa-g-vs", "aria-hidden": "true" }, "or"), card(b, a)));
      focusTo(firstChoice(stage));
    }
    function pick(f, o) {
      const ok = mode === "first" ? f[0] < o[0] : f[5] > o[5]; beep(ok);
      const fact = (x) => "Ali vs " + x[2] + ": " + (x[1] || "date not yet verified") + ", " + METHOD(x) + ", " + ROUNDS(x) + ".";
      stage.innerHTML = "";
      stage.append(el("div", { class: "aa-g-score " + (ok ? "is-ok" : "is-no") }, ok ? "Correct" : "Wrong"), el("p", {}, fact(a)), el("p", {}, fact(b)));
      if (ok) { run++; stage.append(el("button", { type: "button", class: "btn btn-primary aa-g-go", on: { click: next } }, "Next pair")); }
      else {
        if (run > (S[mode] || 0)) { S[mode] = run; save("hilo", S); }
        const text = "Ali Archive Higher or Lower (" + (mode === "first" ? "which came first" : "more rounds") + "): run of " + run + " 🥊 " + location.href.split("?")[0];
        stage.append(el("p", { class: "aa-g-sub" }, "Run " + run + " · Best " + (S[mode] || 0)), shareBtn(text),
          el("button", { type: "button", class: "btn", on: { click: () => go(mode) } }, "Play again"),
          el("button", { type: "button", class: "btn", on: { click: () => { stage.innerHTML = ""; modes.hidden = false; focusTo(firstChoice(modes)); } } }, "Change mode"));
      }
      focusTo(stage.querySelector(".aa-g-score"));
    }
  });
}

// ---------- 3. Who said it? ----------
function who(root) {
  const N = Math.min(10, D.q.length);
  shell(root, TITLE.who, ["You'll see " + N + " short lines that are often credited to Muhammad Ali.", "Decide whether Ali really said it, or whether it's misattributed.", "Every answer shows the evidence and a source link.", "Where the wording itself is disputed, the answer says so and that line isn't scored."], (body) => {
    const S = store("who"); const qs = shuffle(D.q).slice(0, N); let i = 0, score = 0, row = "";
    const scored = qs.filter((q) => q[1] !== 2).length;
    function show() {
      body.innerHTML = "";
      if (i >= qs.length) {
        if (score > (S.b || 0)) { S.b = score; save("who", S); }
        const text = "Ali Archive 'Who said it?' " + score + "/" + scored + " 🥊\n" + row + "\n" + location.href.split("?")[0];
        const sc = el("div", { class: "aa-g-score" }, score + " / " + scored);
        body.append(sc, el("div", { class: "aa-g-grid" }, row), el("p", { class: "aa-g-sub" }, "Best " + (S.b || 0)), shareBtn(text),
          el("button", { type: "button", class: "btn", on: { click: () => { who(root); focusTo(root.querySelector(".aa-g-go")); } } }, "Play again"));
        return focusTo(sc);
      }
      const q = qs[i];
      const fb = el("div", { class: "aa-g-out" });
      const ans = (said) => {
        const disputed = q[1] === 2, ok = !disputed && said === !!q[1];
        if (ok) score++; row += disputed ? "⬜" : ok ? "🟩" : "🟥"; if (!disputed) beep(ok);
        btns.querySelectorAll("button").forEach((b) => (b.disabled = true));
        const verdict = el("div", { class: "aa-g-score " + (disputed ? "" : ok ? "is-ok" : "is-no") }, disputed ? "Disputed: Ali said a version of this, but the exact wording is disputed. Not scored." : (ok ? "Correct. " : "Not quite. ") + (q[1] ? "Ali said it." : "Not Ali."));
        fb.append(verdict,
          el("p", {}, q[2]), el("p", { class: "aa-g-sub" }, "Source: ", q[4] ? el("a", { href: q[4], rel: "noopener nofollow", target: "_blank" }, q[3] || "link") : q[3]),
          el("button", { type: "button", class: "btn btn-primary aa-g-go", on: { click: () => { i++; show(); } } }, i < N - 1 ? "Next quote" : "See score"));
        focusTo(verdict);
      };
      const btns = el("div", { class: "aa-g-opts aa-g-two" },
        el("button", { type: "button", class: "aa-g-opt", on: { click: () => ans(true) } }, "Ali said it"),
        el("button", { type: "button", class: "aa-g-opt", on: { click: () => ans(false) } }, "Not Ali"));
      body.append(el("p", { class: "aa-g-sub" }, "Quote " + (i + 1) + " of " + N + " · Score " + score), el("blockquote", { class: "aa-g-quote" }, "“" + q[0] + "”"), btns, fb);
      if (i > 0) focusTo(firstChoice(btns));
    }
    show();
  });
}

// ---------- 4. Weigh-In: Guess the Weight ----------
const LB = (x) => (x % 1 ? Math.floor(x) + ({ .25: "¼", .5: "½", .75: "¾" }[x % 1] || "") : x) + " lb";
function dial() {
  // scale from 180 to 240 lb across -120..120 degrees; needle eases via CSS (off for reduced motion)
  const ns = "http://www.w3.org/2000/svg", s = document.createElementNS(ns, "svg");
  s.setAttribute("viewBox", "0 0 200 120"); s.setAttribute("class", "aa-w-dial"); s.setAttribute("role", "img");
  let h = '<path d="M20 110 A80 80 0 0 1 180 110" class="aa-w-arc"/>';
  for (let v = 180; v <= 240; v += 5) { const a = ((v - 210) / 30) * 1.0472 * 1.15 - Math.PI / 2, big = v % 10 === 0; h += `<line x1="${100 + Math.cos(a) * 80}" y1="${110 + Math.sin(a) * 80}" x2="${100 + Math.cos(a) * (big ? 68 : 74)}" y2="${110 + Math.sin(a) * (big ? 68 : 74)}" class="aa-w-tick"/>` + (big ? `<text x="${100 + Math.cos(a) * 58}" y="${114 + Math.sin(a) * 58}" class="aa-w-num">${v}</text>` : ""); }
  h += '<g class="aa-w-needle"><line x1="100" y1="110" x2="100" y2="40"/><circle cx="100" cy="110" r="6"/></g>';
  s.innerHTML = h;
  const set = (v) => { const deg = Math.max(-130, Math.min(130, ((v - 210) / 30) * 69)); s.querySelector(".aa-w-needle").style.transform = `rotate(${deg}deg)`; s.setAttribute("aria-label", "Scale reads " + LB(v)); };
  // Drag the needle itself (pointer: mouse, pen, touch); the range slider stays the keyboard/AT control.
  const pick = (e) => { const p = new DOMPoint(e.clientX, e.clientY).matrixTransform(s.getScreenCTM().inverse()); const deg = Math.atan2(p.x - 100, 110 - p.y) * 180 / Math.PI; return Math.round(Math.max(180, Math.min(240, 210 + (deg / 69) * 30)) * 2) / 2; };
  const drag = (cb) => {
    s.classList.add("is-draggable");
    s.addEventListener("pointerdown", (e) => { if (!s.classList.contains("is-draggable") || e.button > 0) return; e.preventDefault(); s.setPointerCapture(e.pointerId); s.classList.add("is-dragging"); cb(pick(e)); });
    s.addEventListener("pointermove", (e) => { if (s.classList.contains("is-dragging")) cb(pick(e)); });
    const end = () => s.classList.remove("is-dragging"); s.addEventListener("pointerup", end); s.addEventListener("pointercancel", end); s.addEventListener("lostpointercapture", end);
  };
  set(180); return { svg: s, set, drag, stop: () => s.classList.remove("is-draggable", "is-dragging") };
}
const mark = (d) => (d <= 1 ? "🟩" : d <= 3 ? "🟨" : d <= 7 ? "🟧" : "🟥");
const pts = (d) => Math.max(0, Math.round(100 - d * 10));
function weigh(root) {
  shell(root, TITLE.weigh, ["You'll see one of Ali's fights: opponent, date and venue.", "Slide to guess what Ali weighed at the official weigh-in, then press Weigh in. The scale settles on the real weight.", "Score up to 100 per fight: within 1 lb 🟩, 3 lb 🟨, 7 lb 🟧, more 🟥.", "Daily: the same 5 fights for everyone each UK day. Free play: 5 random fights.", "Only weights we verified are used. Sources are listed on this page."], (body) => {
    const W = D.w, day = ukDay();
    const modes = el("div", { class: "aa-g-modes" },
      el("button", { type: "button", class: "btn btn-primary", on: { click: () => go(true) } }, "Daily weigh-in"),
      el("button", { type: "button", class: "btn btn-primary", on: { click: () => go(false) } }, "Free play"));
    const stage = el("div"); body.append(modes, stage);
    if (/[?&]fight=\d/.test(location.search)) return go(false);
    function go(daily) {
      let seed = day * 7919 + 104729; const rnd = () => ((seed = (seed * 9301 + 49297) % 233280) / 233280);
      let set = (daily ? shuffle(W, rnd) : shuffle(W)).slice(0, 5);
      const pin = !daily && W.find((x) => x[0] === +new URLSearchParams(location.search).get("fight"));
      if (pin) set = [pin, ...set.filter((x) => x !== pin)].slice(0, 5); let i = 0, tot = 0, row = "";
      const S = store("weigh");
      if (daily && S.d === day) { modes.hidden = true; return done(S.t, S.r, true); }
      modes.hidden = true; round();
      function round() {
        const w = set[i], f = fightOf(w), dl = dial();
        const val = el("output", { class: "aa-w-val" }, "200 lb");
        const sl = el("input", { type: "range", min: "180", max: "240", step: "0.5", value: "200", class: "aa-w-slider", "aria-label": "Your guess in pounds" });
        const upd = (v) => { sl.value = v; val.textContent = LB(+sl.value); dl.set(+sl.value); };
        sl.addEventListener("input", () => upd(+sl.value));
        dl.drag((v) => { if (!sl.disabled) upd(v); });
        const hint = el("p", { class: "aa-g-sub aa-w-hint", id: "aa-w-hint" }, "Drag the needle, or use the slider under the scale, to set your guess.");
        sl.setAttribute("aria-describedby", "aa-w-hint");
        const out = el("div", { class: "aa-g-out" });
        const btn = el("button", { type: "button", class: "btn btn-primary aa-g-go" }, "Weigh in");
        btn.addEventListener("click", () => {
          const g = +sl.value, d = Math.abs(g - w[1]); sl.disabled = true; dl.stop(); btn.remove(); dl.set(w[1]);
          const p = pts(d); tot += p; row += mark(d); beep(d <= 3);
          out.append(el("div", { class: "aa-g-score " + (d <= 3 ? "is-ok" : "is-no") }, "Ali weighed " + LB(w[1]) + " · you were " + (d ? d + " lb out" : "spot on") + " · +" + p),
            el("p", { class: "aa-g-sub" }, f[2] + " weighed " + LB(w[2]) + "."),
            el("button", { type: "button", class: "btn btn-primary aa-g-go", on: { click: () => { i++; i < 5 ? round() : finish(); } } }, i < 4 ? "Next fight" : "See score"));
          focusTo(out.querySelector(".aa-g-score"));
        });
        dl.set(200);
        stage.innerHTML = "";
        stage.append(el("p", { class: "aa-g-sub" }, (daily ? "Daily #" + (day + 1) : "Free play") + " · Fight " + (i + 1) + " of 5 · Score " + tot),
          el("div", { class: "aa-w-fight" }, el("strong", {}, "Ali vs " + f[2]), el("span", {}, (f[1] || "date not yet verified") + " · " + where(f))),
          hint, dl.svg, sl, val, btn, out);
        focusTo(sl);
      }
      function finish() {
        const st = store("weigh");
        if (daily) { delete st.s; delete st.w; st.d = day; st.t = tot; st.r = row; }
        if (tot > (st.b || 0)) st.b = tot; save("weigh", st); done(tot, row, daily);
      }
      function done(t, r, dd) {
        const st = store("weigh");
        const text = "Ali Archive Weigh-In" + (dd ? " #" + (day + 1) : " (free play)") + " ⚖️ " + t + "/500\n" + r + "\n" + location.href.split("?")[0];
        stage.innerHTML = "";
        stage.append(el("div", { class: "aa-g-score" }, t + " / 500"), el("div", { class: "aa-g-grid", "aria-label": "Your results" }, r),
          el("p", { class: "aa-g-sub" }, "Best " + (st.b || 0) + (dd ? " · New fights tomorrow (UK time)" : "")), shareBtn(text),
          el("button", { type: "button", class: "btn", on: { click: () => go(false) } }, "Free play"));
        focusTo(stage.querySelector(".aa-g-score"));
      }
    }
  });
}

// ---------- 5. Who weighed more? ----------
function heavier(root) {
  shell(root, TITLE.heavier, ["You'll see one of Ali's fights.", "Pick who was heavier at the weigh-in: Ali or his opponent.", "Keep going to build a run. One wrong answer ends it.", "Your best run is saved on this device only."], (body) => {
    // A tie has no right answer, so tied weigh-ins are left out of this game.
    const S = store("heavier"), W = D.w.filter((x) => x[1] !== x[2]); let run = 0;
    function next() {
      body.innerHTML = "";
      if (!W.length) { const m = el("p", {}, "Every verified weigh-in so far is a tie, so there is nothing to pick yet."); body.append(m); return focusTo(m); }
      const w = W[Math.floor(Math.random() * W.length)], f = fightOf(w);
      const pick = (ali) => {
        const ok = ali === (w[1] > w[2]); beep(ok);
        body.innerHTML = "";
        body.append(el("div", { class: "aa-g-score " + (ok ? "is-ok" : "is-no") }, ok ? "Correct" : "Wrong"),
          el("p", {}, "Ali " + LB(w[1]) + " · " + f[2] + " " + LB(w[2]) + " (" + Math.abs(w[1] - w[2]) + " lb difference)."));
        if (ok) { run++; body.append(el("button", { type: "button", class: "btn btn-primary aa-g-go", on: { click: next } }, "Next fight")); }
        else {
          if (run > (S.b || 0)) { S.b = run; save("heavier", S); }
          body.append(el("p", { class: "aa-g-sub" }, "Run " + run + " · Best " + (S.b || 0)), shareBtn("Ali Archive 'Who weighed more?' run of " + run + " ⚖️ " + location.href.split("?")[0]),
            el("button", { type: "button", class: "btn", on: { click: () => { run = 0; next(); } } }, "Play again"));
        }
        focusTo(body.querySelector(".aa-g-score"));
      };
      body.append(el("p", { class: "aa-g-sub" }, "Run " + run + " · Best " + (S.b || 0)),
        el("div", { class: "aa-w-fight" }, el("strong", {}, "Ali vs " + f[2]), el("span", {}, (f[1] || "date not yet verified") + " · " + where(f))),
        el("div", { class: "aa-g-opts aa-g-two" },
          el("button", { type: "button", class: "aa-g-opt", on: { click: () => pick(true) } }, "Ali"),
          el("button", { type: "button", class: "aa-g-opt", on: { click: () => pick(false) } }, f[2])));
      focusTo(firstChoice(body));
    }
    next();
  });
}

const G = { fotd, hilo, who, weigh, heavier };
let loading = null;
const load = (url) => (loading ||= fetch(url).then((r) => r.json()).then((d) => (D = d)).catch((e) => { loading = null; throw e; }));
window.AAGames = {
  mount(nodes, dataUrl) {
    return load(dataUrl).then(() => nodes.forEach((n) => {
      const id = n.dataset.id, m = MIN[id];
      if (m && D[m[0]].length < m[1]) return waiting(n, id);
      G[id]?.(n);
    }));
  },
};
})();
