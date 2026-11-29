// Serves the saved pages on 127.0.0.1 so audit.mjs can run exactly as it does against the live site.
// Usage: node serve-snapshots.mjs <snapshotsDir>/<view> <port>
// Stylesheets come from <snapshotsDir>/css via /__css/<name>.css.
// "/about" -> about.html, "/" -> home.html, "/t/<slug>/104" -> topic104.html. Anything else is a 404 (nothing is proxied).
import http from "http";
import fs from "fs";
import path from "path";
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
    res.end(fs.readFileSync(path.join(cssDir, path.basename(u)))); return;
  }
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
