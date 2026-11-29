// Renders the real theme games in a bare page: the initializer (api-initializers/aa-games.js) lazy-loads the games
// asset (theme/assets/gamescode.js) only when a game block is present.
// 0) A page with no game block requests neither the games code nor the games data.
// 1) Real gamesdata: each fight game plays or waits exactly as its minimum says; the quote game plays.
// 2) "paused": too few fights: every fight game shows its own "<name>: coming back soon" heading (all different).
// 3) A synthetic data set shaped like build_games.py output with nulls (unverified fields), a tied weigh-in and every
//    fight on the same round count: every game starts and plays without page errors, "null" never shows, Higher or
//    Lower's rounds mode doesn't hang, focus lands on the result after an answer and on a choice after Next, and a
//    disputed quote is shown as disputed and not scored. No daily streak text anywhere. axe on all.
import fs from "fs"; import path from "path"; import { createRequire } from "module";
const ROOT = path.resolve(path.dirname(new URL(import.meta.url).pathname), "../..");
const require = createRequire(path.join(process.env.NODE_MODULES || path.join(ROOT, "a11y/node_modules"), "x.js"));
const { chromium } = require("playwright");
const axeSrc = fs.readFileSync(require.resolve("axe-core/axe.min.js"), "utf8");
const init = fs.readFileSync(path.join(ROOT, "theme/javascripts/discourse/api-initializers/aa-games.js"), "utf8")
  .replace(/^import .*$/m, "const apiInitializer = (fn) => fn;").replace("export default", "window.AAInit =").replace(/settings\./g, "window.settings.");
const js = fs.readFileSync(path.join(ROOT, "theme/assets/gamescode.js"), "utf8");
// The theme's game rules (plain-CSS lines of common.scss) so axe sees the real target sizes, not bare UA buttons.
const css = fs.readFileSync(path.join(ROOT, "theme/common/common.scss"), "utf8").split("\n").filter((l) => /^(:root|\.aa-[gw]|@media[^{]*\{ *\.aa-g)/.test(l)).join("\n")
  // Stand-in for Discourse core .btn (dark scheme: --primary text on --primary-low), which the bare page lacks.
  + "\n.btn{display:inline-block;padding:8px 14px;background:#3a3834;color:#ede6d6;border:0;text-decoration:none}";
const real = JSON.parse(fs.readFileSync(path.join(ROOT, "theme/assets/gamesdata.js"), "utf8"));
// the minimums live in the theme code; a fight game must wait exactly when the real data is below its minimum
const MIN = Object.fromEntries([...js.matchAll(/(\w+): \["([fw])", (\d+)\]/g)].map((m) => [m[1], [m[2], +m[3]]]));
const fake = { q: real.q, f: [], w: [] };
for (let i = 1; i <= 10; i++) { fake.f.push([i, i % 3 ? `Jan ${i}, 197${i % 10}` : null, `Test Opponent ${i}`, i % 4 ? "W" : "L", i % 2 ? "UD" : null, 12, i % 2 ? "Test City" : null, i % 2 ? "U.S." : null, null, null, i % 2 ? "Test Venue" : null]); fake.w.push([i, 200 + i, i === 3 ? 203 : 205 - i / 2]); }
fake.q = [["Disputed test line", 2, "Wording disputed (test).", "Test source", "https://example.invalid/"], ...real.q.filter((q) => q[1] !== 2).slice(0, 9)]; // exactly 10: all are shown
const paused = { q: real.q, f: real.f.slice(0, 2), w: real.w.slice(0, 2) };
const ids = ["fotd", "hilo", "who", "weigh", "heavier"];
const html = `<!doctype html><html lang="en"><head><meta charset="utf-8"><title>Games harness</title><style>${css}</style></head><body><main><h1>Games</h1><div class="cooked">${ids.map((i) => `<section aria-label="${i}"><div data-wrap="aa-game" data-id="${i}"></div></section>`).join("")}</div></main></body></html>`;
const chrome = `${process.env.HOME}/.cache/ms-playwright/chromium-1243/chrome-linux64/chrome`;
const b = await chromium.launch({ executablePath: fs.existsSync(chrome) ? chrome : undefined });
const fails = []; const ok = (c, m) => { if (!c) fails.push(m); console.log((c ? "PASS " : "FAIL ") + m); };
const SETTINGS = { theme_uploads: { gamesdata: "https://x.invalid/gamesdata", gamescode: "https://x.invalid/gamescode" } };
async function boot(p, data, page) {
  const asked = [];
  await p.route("**/gamesdata", (r) => { asked.push("gamesdata"); r.fulfill({ body: JSON.stringify(data), contentType: "application/json" }); });
  await p.route("**/gamescode", (r) => { asked.push("gamescode"); r.fulfill({ body: js, contentType: "text/javascript" }); });
  await p.setContent(page);
  await p.evaluate(([src, s]) => { window.settings = s; (0, eval)(src); }, [init, SETTINGS]);
  await p.evaluate(() => { let cb; window.AAInit({ decorateCookedElement: (f) => (cb = f) }); cb(document.querySelector(".cooked")); });
  await p.waitForTimeout(400);
  return asked;
}
{ // 0) no game block: nothing games-related is fetched or defined
  const p = await b.newPage();
  const asked = await boot(p, real, `<!doctype html><html lang="en"><head><title>x</title></head><body><main><div class="cooked"><p>An ordinary post.</p></div></main></body></html>`);
  ok(asked.length === 0 && !(await p.evaluate(() => "AAGames" in window)), `page without a game: games code and data not loaded (${asked.join(",") || "none"})`);
  await p.close();
}
for (const [name, data] of [["real", real], ["paused", paused], ["synthetic", fake]]) {
  const p = await b.newPage({ viewport: { width: 375, height: 800 } }); const errs = [];
  p.on("pageerror", (e) => errs.push(String(e)));
  const asked = await boot(p, data, html);
  ok(asked.filter((x) => x === "gamescode").length === 1, `${name}: games code fetched once, on demand (${asked.join(",")})`);
  const heads = await p.evaluate(() => [...document.querySelectorAll('[data-wrap="aa-game"]')].map((n) => [n.dataset.id, n.querySelector("h3")?.textContent || ""]));
  for (const [id, h] of heads) {
    const waits = h.endsWith(": coming back soon");
    if (name !== "synthetic") { const want = id === "who" ? false : data[MIN[id][0]].length < MIN[id][1]; ok(waits === want, `${name} data: ${id} ${want ? "waits for verified fights" : "plays"} (${h})`); }
    else ok(!waits, `synthetic data: ${id} starts (${h})`);
  }
  if (name === "paused") {
    const hs = heads.filter(([id]) => id !== "who").map(([, h]) => h);
    ok(new Set(hs).size === hs.length && hs.every((h) => h.endsWith(": coming back soon") && h.length > 20), `paused: each paused game is visible under its own heading (${hs.join(" | ")})`);
  }
  const streak = await p.evaluate(() => /streak/i.test(document.body.innerText));
  ok(!streak, `${name}: no streak text`);
  if (name === "synthetic") {
    const active = () => p.evaluate(() => { const a = document.activeElement; return a ? a.className + "|" + a.tagName + "|" + (a.textContent || "").slice(0, 40) : ""; });
    // Higher or Lower, rounds mode: every fight has 12 rounds, so no valid pair exists; it must say so, not hang.
    await p.click('[data-id="hilo"] .aa-g-go');
    await p.click('[data-id="hilo"] .aa-g-modes .btn >> nth=1');
    const hl = await p.evaluate(() => document.querySelector('[data-id="hilo"]').innerText);
    ok(/Not enough different verified fights/.test(hl), "synthetic data: Higher or Lower rounds mode with equal rounds reports it instead of looping");
    await p.click('[data-id="hilo"] button:has-text("Change mode")');
    // Who said it?: focus after Play, after answering and after Next; the disputed line is not scored.
    await p.click('[data-id="who"] .aa-g-go');
    ok((await active()).includes("aa-g-opt"), `synthetic data: focus on the first answer after Play (${await active()})`);
    let sawDisputed = false;
    for (let k = 0; k < real.q.length + 1 && k < 10; k++) {
      await p.keyboard.press("Enter");
      const a1 = await active(); ok(a1.includes("aa-g-score"), `who: focus on the result after answer ${k + 1} (${a1})`);
      if (/Disputed/.test(a1)) sawDisputed = true;
      await p.click('[data-id="who"] .aa-g-out .aa-g-go');
      const a2 = await active(); if (k < 9) ok(a2.includes("aa-g-opt") || a2.includes("aa-g-score"), `who: focus after Next ${k + 1} (${a2})`);
    }
    const end = await p.evaluate(() => document.querySelector('[data-id="who"] .aa-g-score')?.textContent || "");
    ok(sawDisputed && / \/ 9$/.test(end), `who: disputed line shown as disputed and not scored (final "${end}")`);
    // Who weighed more?: focus on a choice after Play and on the result after picking (the tied weigh-in #3 is left out).
    await p.click('[data-id="heavier"] .aa-g-go');
    ok((await active()).includes("aa-g-opt"), `heavier: focus on a choice after Play (${await active()})`);
    await p.keyboard.press("Enter");
    ok((await active()).includes("aa-g-score"), `heavier: focus on the result after picking (${await active()})`);
    const tie = await p.evaluate(() => /Test Opponent 3\b/.test(document.querySelector('[data-id="heavier"]').innerText));
    ok(!tie, "heavier: the tied weigh-in is never asked");
    for (const id of ids.filter((x) => !["who", "hilo", "heavier"].includes(x))) {
      await p.click(`[data-id="${id}"] .aa-g-go`);
      const first = await p.$(`[data-id="${id}"] .aa-g-modes .btn, [data-id="${id}"] .aa-g-opt, [data-id="${id}"] .aa-g-card`);
      if (first) await first.click();
      await p.waitForTimeout(150);
      const any = await p.$(`[data-id="${id}"] .aa-g-opt:not([disabled]), [data-id="${id}"] .aa-g-card, [data-id="${id}"] button.btn-primary`);
      if (any) await any.click().catch(() => {});
    }
    const nullShown = await p.evaluate(() => document.body.innerText.includes("null") || document.body.innerText.includes("undefined"));
    ok(!nullShown, "synthetic data: no 'null'/'undefined' shown for unverified fields");
  }
  ok(errs.length === 0, `${name}: no page errors ${errs.join(" | ").slice(0, 200)}`);
  await p.addScriptTag({ content: axeSrc });
  const v = await p.evaluate(async () => (await axe.run(document, { runOnly: { type: "tag", values: ["wcag2a", "wcag2aa", "wcag21aa", "wcag22aa"] } })).violations.map((x) => x.id));
  ok(v.length === 0, `${name}: axe WCAG 2.2 AA clean ${v.join(",")}`);
  await p.screenshot({ path: path.join(ROOT, `fight-explorer/harness/games-${name}.png`), fullPage: true });
  await p.close();
}
await b.close(); console.log(fails.length ? `${fails.length} FAILED` : "ALL PASS"); process.exit(fails.length ? 1 : 0);
