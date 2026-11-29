// Lighthouse accessibility score, before vs after the fix pack, in "snapshot" mode:
// load the live page, (optionally) apply the PR's CSS/footer/JS, then let Lighthouse
// audit the current DOM. Usage: node lh-a11y.mjs <outFile>
import fs from "fs";
import path from "path";
const LH = process.env.LH_DIR || `${process.env.HOME}/.local/lib/node_modules/lighthouse`;
const { snapshot } = await import(`${LH}/core/index.js`);
const puppeteer = (await import(`${LH}/node_modules/puppeteer-core/lib/puppeteer/puppeteer-core.js`)).default;
const repo = path.resolve(path.dirname(new URL(import.meta.url).pathname), "..");
const scss = fs.readFileSync(path.join(repo, "theme/common/common.scss"), "utf8");
const css = scss.slice(scss.indexOf("/* Round 18"));
const footer = fs.readFileSync(path.join(repo, "theme-components/legal-footer/common/footer.html"), "utf8");
const js = fs.readFileSync(path.join(repo, "theme/javascripts/discourse/lib/aa-a11y-fixes.js"), "utf8").replace(/^export /gm, "") + "\napplyStaticPageFixes(document);";
const alts = JSON.parse(fs.readFileSync(path.join(repo, "a11y/drafts/alt-text.json"), "utf8"));
const pages = { home: "/", categories: "/categories", topic104: "/t/who-weighed-more-ali-vs-his-opponents-at-the-weigh-in/104", about: "/about", guidelines: "/guidelines", tos: "/tos", privacy: "/privacy" };
const browser = await puppeteer.launch({ executablePath: "/usr/bin/google-chrome", headless: "new", args: ["--no-sandbox"] });
const out = {};
for (const [vn, vp] of Object.entries({ mobile: { width: 375, height: 812, isMobile: true, deviceScaleFactor: 2 }, desktop: { width: 1280, height: 800, deviceScaleFactor: 1 } })) {
  for (const [name, p] of Object.entries(pages)) {
    for (const mode of ["before", "after"]) {
      const page = await browser.newPage();
      await page.setViewport(vp);
      await page.setRequestInterception(true);
      page.on("request", (r) => (/google-analytics|googletagmanager/.test(r.url()) ? r.abort() : r.continue()));
      await page.goto("https://aliarchive.org" + p, { waitUntil: "load", timeout: 60000 });
      await new Promise((r) => setTimeout(r, 2500));
      if (mode === "after") {
        await page.addStyleTag({ content: css });
        await page.evaluate((html, alts) => {
          const old = document.querySelector(".aa-legal-footer");
          if (old) { const t = document.createElement("template"); t.innerHTML = html.trim(); old.replaceWith(t.content.firstElementChild); }
          for (const img of document.images) { const k = img.getAttribute("alt"); if (k && alts[k]) img.setAttribute("alt", alts[k]); }
        }, footer, alts);
        await page.addScriptTag({ content: js });
      }
      const flags = { onlyCategories: ["accessibility"], formFactor: vn, screenEmulation: { disabled: true } };
      const r = await snapshot(page, { flags });
      const lhr = r.lhr;
      const failing = Object.values(lhr.audits).filter((a) => a.score === 0 && a.scoreDisplayMode === "binary").map((a) => a.id);
      out[`${name}/${vn}/${mode}`] = { score: Math.round(lhr.categories.accessibility.score * 100), failing };
      console.log(name, vn, mode, out[`${name}/${vn}/${mode}`].score, failing.join(","));
      await page.close();
    }
  }
}
await browser.close();
fs.writeFileSync(process.argv[2] || "work/lh-a11y.json", JSON.stringify(out, null, 1));
