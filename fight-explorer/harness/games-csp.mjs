// The games load under the live site's script policy: a nonced theme script creates the <script> for the games asset,
// which 'strict-dynamic' allows. Serves the real initializer, games code and data from a local server with the same
// script-src as aliarchive.org (nonce + 'strict-dynamic'), text/javascript and nosniff. No network beyond 127.0.0.1.
import http from "http"; import fs from "fs"; import path from "path"; import { createRequire } from "module";
const ROOT = path.resolve(path.dirname(new URL(import.meta.url).pathname), "../..");
const require = createRequire(path.join(process.env.NODE_MODULES || path.join(ROOT, "a11y/node_modules"), "x.js"));
const { chromium } = require("playwright");
const init = fs.readFileSync(path.join(ROOT, "theme/javascripts/discourse/api-initializers/aa-games.js"), "utf8")
  .replace(/^import .*$/m, "const apiInitializer = (fn) => fn;").replace("export default", "window.AAInit =").replace(/settings\./g, "window.settings.");
const code = fs.readFileSync(path.join(ROOT, "theme/assets/gamescode.js")), data = fs.readFileSync(path.join(ROOT, "theme/assets/gamesdata.js"));
const N = "harness-nonce";
const srv = http.createServer((q, s) => {
  const asset = { "/uploads/code.js": code, "/uploads/data.js": data }[q.url];
  if (asset) { s.writeHead(200, { "content-type": "text/javascript", "x-content-type-options": "nosniff" }); return s.end(asset); }
  s.writeHead(200, { "content-type": "text/html", "content-security-policy": `base-uri 'self'; object-src 'none'; script-src 'nonce-${N}' 'strict-dynamic' 'wasm-unsafe-eval'` });
  s.end(`<!doctype html><html lang="en"><head><title>CSP harness</title></head><body><div class="cooked"><div data-wrap="aa-game" data-id="who"></div><div data-wrap="aa-game" data-id="fotd"></div></div>
<script nonce="${N}">window.settings={theme_uploads:{gamescode:"/uploads/code.js",gamesdata:"/uploads/data.js"}};${init};let cb;window.AAInit({decorateCookedElement:(f)=>(cb=f)});cb(document.querySelector(".cooked"));</script></body></html>`);
}).listen(0, "127.0.0.1");
const chrome = `${process.env.HOME}/.cache/ms-playwright/chromium-1243/chrome-linux64/chrome`;
const b = await chromium.launch({ executablePath: fs.existsSync(chrome) ? chrome : undefined });
const p = await b.newPage(); const errs = [];
p.on("console", (m) => m.type() === "error" && errs.push(m.text())); p.on("pageerror", (e) => errs.push(String(e)));
await p.goto(`http://127.0.0.1:${srv.address().port}/`); await p.waitForTimeout(1500);
const heads = await p.evaluate(() => [...document.querySelectorAll("[data-wrap] h3")].map((h) => h.textContent));
await b.close(); srv.close();
const pass = heads.length === 2 && errs.length === 0;
console.log(`${pass ? "PASS" : "FAIL"} games load under nonce + 'strict-dynamic' CSP: ${JSON.stringify(heads)} ${errs.join(" | ")}`);
process.exit(pass ? 0 : 1);
