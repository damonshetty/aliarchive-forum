import { chromium } from "playwright";
const B = "http://127.0.0.1:18097";
const b = await chromium.launch({ executablePath: process.env.HOME + "/.cache/ms-playwright/chromium-1243/chrome-linux64/chrome" });
const out = [];
for (const [name, vp] of [["desktop", { width: 1280, height: 900 }], ["m375", { width: 375, height: 800 }], ["m320", { width: 320, height: 800 }]]) {
  const p = await b.newPage({ viewport: vp }); const errs = [];
  p.on("pageerror", e => errs.push(String(e).slice(0, 200)));
  p.on("console", m => { if (m.type() === "error") errs.push(m.text().slice(0, 200)); });
  for (const path of ["/tos", "/guidelines", "/privacy", "/"]) {
    await p.goto(B + path, { waitUntil: "load" }); await p.waitForTimeout(4000);
    const r = await p.evaluate(() => ({
      h1: [...document.querySelectorAll("h1")].map(h => h.textContent.trim()).slice(0, 3),
      pillsNav: !!document.querySelector("nav[data-aa-pills]"),
      roleOnUl: !!document.querySelector(".nav-pills[role]"),
      current: document.querySelector("[data-aa-pills] [aria-current]")?.textContent.trim() || null,
      legalAside: !!document.querySelector("aside.aa-legal-footer"),
      scrollW: document.documentElement.scrollWidth,
      themeErr: !!document.querySelector("#theme-error, .broken-theme-alert-banner, .theme-error"),
    }));
    out.push({ vp: name, path, ...r });
    await p.screenshot({ path: `work/local-check/${path === "/" ? "home" : path.slice(1)}@${name}.png`, fullPage: true });
  }
  out.push({ vp: name, errors: errs });
  await p.close();
}
console.log(JSON.stringify(out, null, 1)); await b.close();
