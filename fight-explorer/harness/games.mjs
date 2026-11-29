// Renders the real theme games (aa-games.js) in a bare page.
// 1) Real gamesdata: fight games show the "waiting for verified fights" panel; the quote game plays.
// 2) A synthetic data set shaped like build_games.py output (null = unverified field) with enough fights:
//    every game starts and plays one step without page errors. axe on both.
import fs from "fs"; import path from "path"; import { createRequire } from "module";
const ROOT = path.resolve(path.dirname(new URL(import.meta.url).pathname), "../..");
const require = createRequire(path.join(process.env.NODE_MODULES || path.join(ROOT, "a11y/node_modules"), "x.js"));
const { chromium } = require("playwright");
const axeSrc = fs.readFileSync(require.resolve("axe-core/axe.min.js"), "utf8");
const js = fs.readFileSync(path.join(ROOT, "theme/javascripts/discourse/api-initializers/aa-games.js"), "utf8")
  .replace(/^import .*$/m, "const apiInitializer = (fn) => fn;").replace("export default", "window.AAInit =").replace(/settings\./g, "window.settings.");
// The theme's game rules (plain-CSS lines of common.scss) so axe sees the real target sizes, not bare UA buttons.
const css = fs.readFileSync(path.join(ROOT, "theme/common/common.scss"), "utf8").split("\n").filter((l) => /^(:root|\.aa-[gw]|@media[^{]*\{ *\.aa-g)/.test(l)).join("\n")
  // Stand-in for Discourse core .btn (dark scheme: --primary text on --primary-low), which the bare page lacks.
  + "\n.btn{display:inline-block;padding:8px 14px;background:#3a3834;color:#ede6d6;border:0;text-decoration:none}";
const real = JSON.parse(fs.readFileSync(path.join(ROOT, "theme/assets/gamesdata.js"), "utf8"));
// the minimums live in the theme code; a fight game must wait exactly when the real data is below its minimum
const MIN = Object.fromEntries([...js.matchAll(/(\w+): \["([fw])", (\d+)\]/g)].map((m) => [m[1], [m[2], +m[3]]]));
const fake = { q: real.q, f: [], w: [] };
for (let i = 1; i <= 10; i++) { fake.f.push([i, `Jan ${i}, 197${i % 10}`, `Test Opponent ${i}`, i % 4 ? "W" : "L", "UD", 5 + i, "Test City", "U.S.", null, null, i % 2 ? "Test Venue" : null]); fake.w.push([i, 200 + i, 205 - i / 2]); }
const ids = ["fotd", "hilo", "who", "weigh", "heavier"];
const html = `<!doctype html><html lang="en"><head><meta charset="utf-8"><title>Games harness</title><style>${css}</style></head><body><main><h1>Games</h1><div class="cooked">${ids.map((i) => `<section aria-label="${i}"><div data-wrap="aa-game" data-id="${i}"></div></section>`).join("")}</div></main></body></html>`;
const chrome = `${process.env.HOME}/.cache/ms-playwright/chromium-1243/chrome-linux64/chrome`;
const b = await chromium.launch({ executablePath: fs.existsSync(chrome) ? chrome : undefined });
const fails = []; const ok = (c, m) => { if (!c) fails.push(m); console.log((c ? "PASS " : "FAIL ") + m); };
for (const [name, data] of [["real", real], ["synthetic", fake]]) {
  const p = await b.newPage({ viewport: { width: 375, height: 800 } }); const errs = [];
  p.on("pageerror", (e) => errs.push(String(e)));
  await p.route("**/gamesdata", (r) => r.fulfill({ body: JSON.stringify(data), contentType: "application/json" }));
  await p.setContent(html);
  await p.evaluate((src) => { window.settings = { theme_uploads: { gamesdata: "https://x.invalid/gamesdata" } }; (0, eval)(src); }, js);
  await p.evaluate(() => { let cb; window.AAInit({ decorateCookedElement: (f) => (cb = f) }); cb(document.querySelector(".cooked")); });
  await p.waitForTimeout(300);
  const heads = await p.evaluate(() => [...document.querySelectorAll('[data-wrap="aa-game"]')].map((n) => [n.dataset.id, n.querySelector("h3")?.textContent || ""]));
  for (const [id, h] of heads) {
    const waits = h === "Coming back soon";
    if (name === "real") { const want = id === "who" ? false : real[MIN[id][0]].length < MIN[id][1]; ok(waits === want, `real data: ${id} ${want ? "waits for verified fights" : "plays"} (${h})`); }
    else ok(!waits, `synthetic data: ${id} starts (${h})`);
  }
  if (name === "synthetic") {
    for (const id of ids) {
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
