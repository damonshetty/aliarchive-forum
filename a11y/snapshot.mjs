// Saves a LOCAL COPY of the public pages the axe gate audits, so CI never has to touch the live site.
// Usage: node snapshot.mjs <outDir>     (run by a person when the live pages change; read-only GETs, one per page and view)
//   <outDir>/app-desktop|app-m375|app-m320/<page>.html  the rendered app view at each width, scripts removed
//   <outDir>/crawler/<page>.html  the server-rendered crawler view fetched with the identifying bot UA
//   <outDir>/css/<hash>.css       each stylesheet saved once, linked from the pages as /__css/<hash>.css
// Images are replaced by a same-size placeholder (alt text and size kept) so the copy needs no network and holds no user uploads.
// Analytics hosts are blocked while capturing and the cookie banner is never accepted.
import { chromium } from "playwright";
import fs from "fs";
import path from "path";
import { createHash } from "crypto";

const outDir = process.argv[2];
if (!outDir) { console.error("usage: node snapshot.mjs <outDir>"); process.exit(2); }
const BASE = process.env.SNAPSHOT_BASE || "https://aliarchive.org";
const BOT_UA = "AliArchiveA11yBot/1.0 (+https://aliarchive.org; read-only accessibility snapshot)";
export const PAGES = {
  home: "/", latest: "/latest", categories: "/categories",
  topic104: "/t/who-weighed-more-ali-vs-his-opponents-at-the-weigh-in/104",
  about: "/about", guidelines: "/guidelines", tos: "/tos", privacy: "/privacy",
};
const PLACEHOLDER = "data:image/svg+xml;utf8," + encodeURIComponent("<svg xmlns='http://www.w3.org/2000/svg' width='8' height='8'><rect width='8' height='8' fill='#555'/></svg>");
const sleep = (ms) => new Promise((r) => setTimeout(r, ms));

async function get(url, ua) {
  await sleep(1000); // polite: one request a second
  const r = await fetch(url, { headers: { "user-agent": ua || BOT_UA, accept: "*/*" } });
  if (!r.ok) throw new Error(`${r.status} ${url}`);
  return r.text();
}

// Stylesheets are saved once under <outDir>/css (the same files serve every page) and linked as /__css/<name>.css.
const cssCache = new Map();
async function saveCss(url, ua) {
  if (cssCache.has(url)) return cssCache.get(url);
  let css = await get(url, ua);
  css = css.replace(/url\(\s*(["']?)(\/[^)"']+)\1\s*\)/g, (_, q, p) => `url(${q}${BASE}${p}${q})`); // font URLs stay absolute (blocked when auditing offline)
  const name = createHash("sha1").update(url).digest("hex").slice(0, 16) + ".css";
  fs.mkdirSync(path.join(outDir, "css"), { recursive: true });
  fs.writeFileSync(path.join(outDir, "css", name), css);
  cssCache.set(url, name);
  return name;
}

// Point every stylesheet at the saved copy, drop scripts and preloads, replace images, make the document self-contained.
async function freeze(html, ua) {
  const links = [...html.matchAll(/<link\b[^>]*rel=["']stylesheet["'][^>]*>/gi)];
  for (const m of links) {
    const href = /href=["']([^"']+)["']/i.exec(m[0])?.[1];
    if (!href) continue;
    const name = await saveCss(new URL(href.replace(/&amp;/g, "&"), BASE).toString(), ua);
    html = html.replace(m[0], m[0].replace(/href=["'][^"']+["']/i, `href="/__css/${name}"`));
  }
  return html
    .replace(/<script\b[\s\S]*?<\/script>/gi, "")
    .replace(/<link\b[^>]*rel=["'](?:preload|prefetch|modulepreload|preconnect|dns-prefetch)["'][^>]*>/gi, "")
    .replace(/(<img\b[^>]*?)\ssrcset=["'][^"']*["']/gi, "$1")
    .replace(/(<img\b[^>]*?\ssrc=)["'][^"']*["']/gi, `$1"${PLACEHOLDER}"`)
    .replace(/<base\b[^>]*>/gi, "");
}

fs.mkdirSync(path.join(outDir, "crawler"), { recursive: true });

// Crawler view: a plain GET with the bot UA.
for (const [name, p] of Object.entries(PAGES)) {
  const raw = await get(BASE + p, BOT_UA);
  fs.writeFileSync(path.join(outDir, "crawler", `${name}.html`), await freeze(raw, BOT_UA));
  console.log("crawler", name);
}

// App view: render in a browser (normal browser UA, as the audits always did) at each audited width, then serialise the DOM.
// Discourse lays pages out differently per width, so each width gets its own copy: app-desktop, app-m375, app-m320.
const VIEWPORTS = { desktop: [1280, 800], m375: [375, 812], m320: [320, 568] };
const chrome = process.env.CHROME || `${process.env.HOME}/.cache/ms-playwright/chromium-1243/chrome-linux64/chrome`;
const browser = await chromium.launch({ executablePath: fs.existsSync(chrome) ? chrome : undefined });
for (const [vn, [w, h]] of Object.entries(VIEWPORTS)) {
  fs.mkdirSync(path.join(outDir, `app-${vn}`), { recursive: true });
  const ctx = await browser.newContext({ viewport: { width: w, height: h }, locale: "en-GB", colorScheme: "dark" });
  await ctx.route(/google-analytics\.com|googletagmanager\.com|analytics\.google\.com/, (r) => r.abort());
  const page = await ctx.newPage();
  for (const [name, p] of Object.entries(PAGES)) {
    await page.goto(BASE + p, { waitUntil: "load", timeout: 60000 });
    await page.waitForTimeout(2500);
    await page.waitForSelector("#main-outlet h1, #main-outlet h2, body.crawler", { timeout: 10000 }).catch(() => {});
    const html = "<!DOCTYPE html>\n" + (await page.evaluate(() => document.documentElement.outerHTML));
    fs.writeFileSync(path.join(outDir, `app-${vn}`, `${name}.html`), await freeze(html, undefined));
    console.log(`app-${vn}`, name);
  }
  await ctx.close();
}
await browser.close();
fs.writeFileSync(path.join(outDir, "README.txt"), `Local copy of the public pages for the axe gate. Captured ${new Date().toISOString()} from ${BASE}. Refresh with: node snapshot.mjs snapshots\n`);
