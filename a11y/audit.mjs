// Ali Archive accessibility audit (WCAG 2.2 AA via axe-core + DOM checks + screenshots).
// Usage: node audit.mjs <baseUrl> <outDir> [--inject-css file.css] [--inject-js file.js] [--after] [--offline] [--pages a,b] [--viewports desktop,m375,m320]
// CI runs it with --after --offline against a saved local copy served by serve-snapshots.mjs (see snapshot.mjs); no live site.
// Uses a NORMAL browser user agent so the real Ember app renders (not the crawler view).
// Read-only: page loads only. Nothing is clicked except nothing; the cookie banner is left alone.
import { chromium } from "playwright";
import fs from "fs";
import path from "path";
import { createRequire } from "module";
const require = createRequire(import.meta.url);
const axeSrc = fs.readFileSync(require.resolve("axe-core/axe.min.js"), "utf8");

const [base, outDir, ...rest] = process.argv.slice(2);
const opt = (n) => { const i = rest.indexOf(n); return i >= 0 ? rest[i + 1] : null; };
const injectCss = opt("--inject-css") ? fs.readFileSync(opt("--inject-css"), "utf8") : null;
const injectJs = opt("--inject-js") ? fs.readFileSync(opt("--inject-js"), "utf8") : null;
const after = rest.includes("--after");
const repo = path.resolve(path.dirname(new URL(import.meta.url).pathname), "..");
const scss = fs.readFileSync(path.join(repo, "theme/common/common.scss"), "utf8");
const afterCss = after ? scss.slice(scss.indexOf("/* Round 18")) : null;
const afterFooter = after ? fs.readFileSync(path.join(repo, "theme-components/legal-footer/common/footer.html"), "utf8") : null;
const afterJs = after ? fs.readFileSync(path.join(repo, "theme/javascripts/discourse/lib/aa-a11y-fixes.js"), "utf8").replace(/^export /gm, "") + "\napplyStaticPageFixes(document);" : null;
const altDrafts = after ? JSON.parse(fs.readFileSync(path.join(repo, "a11y/drafts/alt-text.json"), "utf8")) : {};
const h1Drafts = after ? JSON.parse(fs.readFileSync(path.join(repo, "a11y/drafts/static-page-h1.json"), "utf8")) : {};
const pagesArg = opt("--pages");
const allPages = {
  home: "/", latest: "/latest", categories: "/categories",
  topic104: "/t/who-weighed-more-ali-vs-his-opponents-at-the-weigh-in/104",
  about: "/about", guidelines: "/guidelines", tos: "/tos", privacy: "/privacy",
};
const pages = pagesArg ? Object.fromEntries(pagesArg.split(",").map((k) => [k, allPages[k]])) : allPages;
const allVps = { desktop: [1280, 800], m375: [375, 812], m320: [320, 568] };
const vpArg = opt("--viewports");
const vps = vpArg ? Object.fromEntries(vpArg.split(",").map((k) => [k, allVps[k]])) : allVps;
fs.mkdirSync(outDir, { recursive: true });
const chrome = process.env.CHROME || `${process.env.HOME}/.cache/ms-playwright/chromium-1243/chrome-linux64/chrome`;
const browser = await chromium.launch({ executablePath: fs.existsSync(chrome) ? chrome : undefined });
const out = {};
for (const [vn, [w, h]] of Object.entries(vps)) {
  const ua = opt("--ua");
  const ctx = await browser.newContext({ ...(ua ? { userAgent: ua } : {}), viewport: { width: w, height: h }, locale: "en-GB", colorScheme: "dark" });
  // Block analytics hosts outright so nothing can be sent even by accident.
  await ctx.route(/google-analytics\.com|googletagmanager\.com|analytics\.google\.com/, (r) => r.abort());
  // --offline (CI): the pages are a saved local copy, so NOTHING may leave 127.0.0.1. Fonts and anything else external are refused.
  if (rest.includes("--offline")) await ctx.route((u) => !["127.0.0.1", "localhost"].includes(u.hostname) && u.protocol.startsWith("http"), (r) => r.abort());
  const p = await ctx.newPage();
  for (const [pn, pth] of Object.entries(pages)) {
    const key = `${pn}@${vn}`;
    const o = {};
    try {
      for (let attempt = 0; ; attempt++) {  // up to two retries: CI and box networks blip (ERR_NETWORK_CHANGED, interrupted navigation)
        try { await p.goto(base + pth, { waitUntil: "load", timeout: 60000 }); break; }
        catch (e) { if (attempt >= 2) throw e; await p.waitForTimeout(3000); }
      }
      await p.waitForTimeout(2500);
      // The Ember app can still be rendering on a slow runner: give the main content up to 10 s more.
      await p.waitForSelector("#main-outlet h1, #main-outlet h2, body.crawler", { timeout: 10000 }).catch(() => {});
      o.url = p.url();
      o.crawlerView = await p.evaluate(() => !!document.querySelector("body.crawler, .crawler-nav, .noscript-footer-nav") || !document.querySelector("#main-outlet-wrapper"));
      if (injectCss) await p.addStyleTag({ content: injectCss });
      if (after) {
        await p.addStyleTag({ content: afterCss });
        await p.evaluate(({ html, alts }) => {
          const old = document.querySelector(".aa-legal-footer");
          if (old) { const t = document.createElement("template"); t.innerHTML = html.trim(); old.replaceWith(t.content.firstElementChild); }
          // Simulates the drafted post edits (alt text) so their effect can be measured.
          for (const img of document.images) { const k = img.getAttribute("alt"); if (k && alts[k]) img.setAttribute("alt", alts[k]); }
        }, { html: afterFooter, alts: altDrafts });
        // Theme JS only runs in the app view; crawler view gets CSS and footer HTML only.
        const isCrawler = await p.evaluate(() => document.body.classList.contains("crawler"));
        if (!isCrawler) await p.addScriptTag({ content: afterJs });
        // Simulates the drafted first-line '# Title' edit of the static pages (drafts/static-page-h1.json) in the crawler view.
        if (isCrawler && h1Drafts[pn]) await p.evaluate((text) => {
          const c = document.querySelector("[itemprop=mainContentOfPage]") || document.querySelector("main, #main-outlet, body");
          if (c && !c.querySelector("h1")) { const h = document.createElement("h1"); h.textContent = text; c.prepend(h); }
        }, h1Drafts[pn].h1);
      }
      if (injectJs) { await p.addScriptTag({ content: injectJs }); await p.waitForTimeout(300); }
      // Hide the consent banner for screenshots/axe only if it covers content? No: keep it, it is part of the page.
      await p.addScriptTag({ content: axeSrc });
      o.axe = await p.evaluate(async () => {
        const r = await axe.run(document, { runOnly: { type: "tag", values: ["wcag2a", "wcag2aa", "wcag21a", "wcag21aa", "wcag22aa", "best-practice"] } });
        return r.violations.map((v) => ({ id: v.id, impact: v.impact, nodes: v.nodes.length, sel: v.nodes.slice(0, 5).map((n) => n.target.join(" ")) }));
      });
      o.dom = await p.evaluate(() => {
        const de = document.documentElement;
        const act = document.querySelector(".nav-pills a.active, .nav-pills .active a");
        const cs = act && getComputedStyle(act);
        const t = document.querySelector(".post-info .post-date, time.post-time, .relative-date");
        const tcs = t && getComputedStyle(t);
        return {
          scrollW: de.scrollWidth, clientW: de.clientWidth,
          h1: [...document.querySelectorAll("h1")].map((h) => h.innerText.trim().slice(0, 60)),
          activeTab: act ? { text: act.innerText.trim(), color: cs.color, bg: cs.backgroundColor } : null,
          time: t ? { cls: t.className, color: tcs.color } : null,
          imgsNoAlt: [...document.images].filter((i) => !i.hasAttribute("alt")).map((i) => i.src.slice(-50)),
          imgsFileAlt: [...document.images].filter((i) => /\.(png|jpe?g|webp|gif)$/i.test(i.alt || "")).map((i) => i.alt),
        };
      });
      await p.screenshot({ path: path.join(outDir, `${key}.png`), fullPage: false });
    } catch (e) { o.error = String(e).slice(0, 200); }
    out[key] = o;
    console.log(key, JSON.stringify({ axe: (o.axe || []).map((v) => `${v.id}(${v.impact},${v.nodes})`), ...o.dom, error: o.error }));
  }
  await ctx.close();
}
await browser.close();
fs.writeFileSync(path.join(outDir, "results.json"), JSON.stringify(out, null, 1));
