// Renders the real theme explorer (aa-explorer.js) with the built data in a bare page and checks it:
// 61 rows, status badges and filter, disputed provenance visible, axe WCAG 2.2 AA, no horizontal scroll at 320 px.
// Usage: node fight-explorer/harness/check.mjs   (needs playwright + axe-core, e.g. from a11y/node_modules)
import fs from "fs"; import path from "path"; import { createRequire } from "module";
const ROOT = path.resolve(path.dirname(new URL(import.meta.url).pathname), "../..");
const NM = process.env.NODE_MODULES || path.join(ROOT, "a11y/node_modules");
const require = createRequire(path.join(NM, "x.js"));
const { chromium } = require("playwright");
const axeSrc = fs.readFileSync(require.resolve("axe-core/axe.min.js"), "utf8");
let js = fs.readFileSync(path.join(ROOT, "theme/javascripts/discourse/api-initializers/aa-explorer.js"), "utf8")
  .replace(/^import .*$/m, "const apiInitializer = (fn) => fn;").replace("export default", "window.AAInit =");
const stats = JSON.parse(fs.readFileSync(path.join(ROOT, "fight-explorer/data/fights.json"), "utf8")).stats.by_status; // expected counts come from the built data
const data = fs.readFileSync(path.join(ROOT, "theme/assets/explorerdata.js"), "utf8");
const css = fs.readFileSync(path.join(ROOT, "theme/common/common.scss"), "utf8").split("/* Fight explorer: source status */")[1] || "";
const html = `<!doctype html><html lang="en"><head><meta charset="utf-8"><title>Explorer harness</title><style>body{font:16px sans-serif;margin:8px;color:#111;background:#fff;--success:#1b6e20;--danger:#b00020}${css} .aa-ex-tablewrap{overflow-x:auto}</style></head>
<body><main><h1>Fight explorer</h1><div class="cooked"><div data-wrap="aa-explorer"></div></div></main></body></html>`;
const chrome = `${process.env.HOME}/.cache/ms-playwright/chromium-1243/chrome-linux64/chrome`;
const b = await chromium.launch({ executablePath: fs.existsSync(chrome) ? chrome : undefined });
const fails = []; const ok = (c, m) => { if (!c) fails.push(m); console.log((c ? "PASS " : "FAIL ") + m); };
for (const [w, h] of [[1280, 900], [320, 640]]) {
  const p = await b.newPage({ viewport: { width: w, height: h } });
  await p.route("**/explorerdata", (r) => r.fulfill({ body: data, contentType: "application/json" }));
  await p.goto("about:blank"); await p.setContent(html);
  await p.evaluate((src) => { window.settings = { theme_uploads: { explorerdata: "https://x.invalid/explorerdata" } }; (0, eval)(src); }, js.replace(/settings\./g, "window.settings."));
  await p.evaluate(() => { let cb; window.AAInit({ decorateCookedElement: (f) => (cb = f) }); cb(document.querySelector(".cooked")); });
  await p.waitForSelector(".aa-ex-table tbody tr");
  const r = await p.evaluate(() => ({
    rows: document.querySelectorAll(".aa-ex-table tbody tr").length,
    cover: document.querySelector(".aa-ex-cover")?.textContent || "",
    badges: [...document.querySelectorAll(".aa-ex-st")].map((e) => e.textContent),
    disputed: [...document.querySelectorAll(".aa-ex-src li")].map((e) => e.textContent).filter((t) => t.includes("DISPUTED")),
    checkedLines: [...document.querySelectorAll(".aa-ex-cite")].filter((e) => /read: (full text|excerpt|abstract); checked \d{1,2} \w{3} \d{4}/.test(e.textContent) && e.querySelector("q") && e.querySelector("a[href^='https://']")).length,
    cites: document.querySelectorAll(".aa-ex-cite").length,
    credit: document.querySelector(".aa-ex-credit")?.textContent || "",
    scrollW: document.documentElement.scrollWidth,
  }));
  ok(r.rows === 61, `${w}px: 61 rows (got ${r.rows})`);
  ok(new RegExp(`${stats.verified} of 61 fights fully verified`).test(r.cover), `${w}px: coverage line: ${r.cover.slice(0, 80)}…`);
  ok(r.badges.filter((t) => t === "Not yet verified").length === stats.unverified, `${w}px: ${stats.unverified} 'Not yet verified' badges`);
  ok(r.disputed.some((t) => t.includes("1:00") && t.includes("1:54") && t.includes("2:12 (old record")), `${w}px: #21 disputed time shows both readings and the old-record reading`);
  ok(r.disputed.some((t) => t.includes("1:15") && t.includes("2:15 (old record")), `${w}px: #19 time 1:15 shown as disputed`);
  ok(r.disputed.some((t) => t.startsWith("Method DISPUTED") && t.includes("RTD") && t.includes("KO") && t.includes("TKO")), `${w}px: #60 method shows the three readings`);
  ok(r.disputed.some((t) => t.startsWith("Round DISPUTED") && t.includes("10/15") && t.includes("11/15")), `${w}px: #60 round shows 10 and 11`);
  ok(/Professional boxing record/.test(r.credit) && /revision 1376342853/.test(r.credit), `${w}px: credit names the table and the revision`);
  ok(r.cites > 0 && r.checkedLines === r.cites, `${w}px: every citation shows quote, link, how it was read and the checked-on date (${r.checkedLines}/${r.cites})`);
  ok(/CC BY-SA 4\.0/.test(r.credit) && /Wikipedia/.test(r.credit), `${w}px: CC BY-SA credit for the Wikipedia-derived values`);
  ok(r.scrollW <= w, `${w}px: no page-level horizontal scroll (${r.scrollW})`);
  await p.selectOption('select[aria-label="Source check"]', "v");
  const nv = await p.evaluate(() => document.querySelectorAll(".aa-ex-table tbody tr").length);
  ok(nv === stats.verified, `${w}px: 'Verified' filter shows ${stats.verified} fights (got ${nv})`);
  await p.selectOption('select[aria-label="Source check"]', "");
  await p.addScriptTag({ content: axeSrc });
  const v = await p.evaluate(async () => (await axe.run(document, { runOnly: { type: "tag", values: ["wcag2a", "wcag2aa", "wcag21aa", "wcag22aa"] } })).violations.map((x) => x.id + "(" + x.nodes.length + ")"));
  ok(v.length === 0, `${w}px: axe WCAG 2.2 AA clean ${v.join(",")}`);
  await p.screenshot({ path: path.join(ROOT, `fight-explorer/harness/explorer@${w}.png`) });
  await p.close();
}
await b.close();
console.log(fails.length ? `${fails.length} FAILED` : "ALL PASS"); process.exit(fails.length ? 1 : 0);
