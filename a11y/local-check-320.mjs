// 320 px reflow + axe check of signed-in pages (profile, preferences, admin) on the THROWAWAY local
// Discourse from local-discourse.sh (empty, no forum data). Signs in with a local-only throwaway
// password (work/, gitignored, deleted by `down`); nothing here touches the live site.
import { chromium } from "playwright";
import fs from "fs";
import { createRequire } from "module";
const require = createRequire(import.meta.url);
const axeSrc = fs.readFileSync(require.resolve("axe-core/axe.min.js"), "utf8");
const B = "http://127.0.0.1:18097";
// SAFE=1: same pages in Discourse safe mode (no themes), to tell theme-caused issues from core ones.
const SAFE = process.env.SAFE === "1"; const Q = SAFE ? "?safe_mode=no_themes" : ""; const TAG = SAFE ? "core" : "theme";
const pw = fs.readFileSync("work/local-discourse/pw", "utf8").trim();  // local-only throwaway password
const pages = {
  profile: "/u/local_admin/summary", activity: "/u/local_admin/activity",
  "prefs-account": "/u/local_admin/preferences/account", "prefs-profile": "/u/local_admin/preferences/profile",
  "prefs-interface": "/u/local_admin/preferences/interface", "prefs-notifications": "/u/local_admin/preferences/notifications",
  "admin-dashboard": "/admin", "admin-users": "/admin/users/list/active", "admin-themes": "/admin/customize/themes",
};
const chrome = `${process.env.HOME}/.cache/ms-playwright/chromium-1243/chrome-linux64/chrome`;
const browser = await chromium.launch({ executablePath: fs.existsSync(chrome) ? chrome : undefined });
const ctx = await browser.newContext({ viewport: { width: 320, height: 640 }, colorScheme: "dark" });
const p = await ctx.newPage();
// Normal session sign-in (CSRF token + POST /session), so the pages behave exactly as for a signed-in member.
await p.goto(B + "/", { waitUntil: "load" });
const csrf = (await (await ctx.request.get(B + "/session/csrf.json", { headers: { "X-Requested-With": "XMLHttpRequest" } })).json()).csrf;
const login = await ctx.request.post(B + "/session.json", { form: { login: "local_admin", password: pw },
  headers: { "X-CSRF-Token": csrf, "X-Requested-With": "XMLHttpRequest" } });
if (!login.ok()) throw new Error("local sign-in failed: " + login.status());
fs.mkdirSync(`work/local-320/${TAG}`, { recursive: true });
const out = {};
for (const [name, path] of Object.entries(pages)) {
  await p.goto(B + path + Q, { waitUntil: "load", timeout: 60000 });
  await p.waitForTimeout(3500);
  await p.addScriptTag({ content: axeSrc });
  const axe = await p.evaluate(async () => (await axe.run(document, { runOnly: { type: "tag", values: ["wcag2a", "wcag2aa", "wcag21aa", "wcag22aa"] } }))
    .violations.map((v) => ({ id: v.id, impact: v.impact, nodes: v.nodes.length, sel: v.nodes.slice(0, 3).map((n) => n.target.join(" ")) })));
  const dom = await p.evaluate(() => {
    const de = document.documentElement, vw = de.clientWidth;
    const wide = [...document.querySelectorAll("#main-outlet *")].filter((e) => { const r = e.getBoundingClientRect(); return r.width > 0 && r.right > vw + 1 && getComputedStyle(e).position !== "fixed"; })
      .filter((e) => !e.closest("[style*='overflow'], .overflow-x-scroll, table, .directory-table, .admin-detail, pre"))
      .slice(0, 5).map((e) => e.tagName.toLowerCase() + (e.className && typeof e.className === "string" ? "." + e.className.split(" ").slice(0, 2).join(".") : ""));
    return { url: location.pathname, themed: !document.querySelector("body.safe-mode, .safe-mode") && !location.search.includes("safe_mode"), signedIn: !!document.querySelector(".current-user, #current-user"), scrollW: de.scrollWidth, clientW: vw, wide };
  });
  await p.screenshot({ path: `work/local-320/${TAG}/${name}@m320.png`, fullPage: false });
  out[name] = { ...dom, axe };
  console.log(name, JSON.stringify({ signedIn: dom.signedIn, url: dom.url, scrollW: dom.scrollW, wide: dom.wide, axe: axe.map((v) => `${v.id}(${v.impact},${v.nodes})`) }));
}
fs.writeFileSync(`work/local-320/${TAG}/results.json`, JSON.stringify(out, null, 1));
await browser.close();
