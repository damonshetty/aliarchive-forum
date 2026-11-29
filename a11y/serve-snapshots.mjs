// Serves the saved pages on 127.0.0.1 so audit.mjs can run exactly as it does against the live site.
// Usage: node serve-snapshots.mjs <snapshotsDir>/<view> <port>
// Stylesheets come from <snapshotsDir>/css via /__css/<name>.css.
// Fonts: the theme's own fonts are in the repo (theme/assets/*.woff2; Discourse names an upload by its SHA-1, so
// /uploads/.../<sha1>.woff2 is served from the file with that hash). Core's Inter is stood in by the theme's Inter.
// Without them CI would fall back to whatever fonts the runner has and measure a different layout.
// "/about" -> about.html, "/" -> home.html, "/t/<slug>/104" -> topic104.html. Anything else is a 404 (nothing is proxied).
import http from "http";
import fs from "fs";
import path from "path";
import crypto from "crypto";
const ASSETS = path.resolve(path.dirname(new URL(import.meta.url).pathname), "../theme/assets");
const FONTS = Object.fromEntries(fs.readdirSync(ASSETS).filter((f) => f.endsWith(".woff2"))
  .map((f) => [crypto.createHash("sha1").update(fs.readFileSync(path.join(ASSETS, f))).digest("hex"), path.join(ASSETS, f)]));
const fontFor = (u) => { const m = u.match(/\/uploads\/default\/original\/\w+\/([0-9a-f]{40})\.woff2$/); if (m) return FONTS[m[1]]; if (u === "/fonts/InterVariable.woff2") return path.join(ASSETS, "inter.woff2"); return null; };
const MAP = {
  "/": "home", "/latest": "latest", "/categories": "categories", "/about": "about", "/guidelines": "guidelines", "/tos": "tos", "/privacy": "privacy",
  "/t/who-weighed-more-ali-vs-his-opponents-at-the-weigh-in/104": "topic104",
};
export function serve(dir, port) {
const cssDir = path.join(path.dirname(dir), "css");
const server = http.createServer((req, res) => {
  const u = new URL(req.url, "http://x").pathname;
  if (/^\/__css\/[0-9a-f]{16}\.css$/.test(u) && fs.existsSync(path.join(cssDir, path.basename(u)))) {
    res.writeHead(200, { "content-type": "text/css; charset=utf-8", "cache-control": "no-store" });
    // font URLs point at the live host; make them local so --offline still loads them
    res.end(fs.readFileSync(path.join(cssDir, path.basename(u)), "utf8").replace(/https:\/\/aliarchive\.org(\/(?:uploads\/default\/original\/\w+\/[0-9a-f]{40}|fonts\/InterVariable)\.woff2)/g, "$1")); return;
  }
  const font = fontFor(u);
  if (font) { res.writeHead(200, { "content-type": "font/woff2", "cache-control": "no-store" }); res.end(fs.readFileSync(font)); return; }
  const name = MAP[new URL(req.url, "http://x").pathname.replace(/(.)\/$/, "$1")];
  const file = name && path.join(dir, `${name}.html`);
  if (!file || !fs.existsSync(file)) { res.writeHead(404); res.end("not in the local copy"); return; }
  res.writeHead(200, { "content-type": "text/html; charset=utf-8", "cache-control": "no-store" });
  res.end(fs.readFileSync(file));
});
return new Promise((resolve) => server.listen(Number(port), "127.0.0.1", () => resolve(server)));
}

if (import.meta.url === `file://${process.argv[1]}`) {
  const [dir, port] = process.argv.slice(2);
  await serve(dir, port);
  console.log(`serving ${dir} on http://127.0.0.1:${port}`);
}
