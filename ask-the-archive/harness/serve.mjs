// Serves the harness and proxies /ask-api/* to the local API. 127.0.0.1 only.
import http from "node:http";
import fs from "node:fs";
import path from "node:path";
const here = path.dirname(new URL(import.meta.url).pathname);
const comp = path.resolve(here, "../../theme-components/ask-the-archive");
const API = process.env.ASK_API || "http://127.0.0.1:18110";
const files = {
  "/": [path.join(here, "index.html"), "text/html"],
  "/aa-ask-ui.js": [path.join(comp, "javascripts/discourse/lib/aa-ask-ui.js"), "text/javascript"],
  "/component.css": [path.join(comp, "common/common.scss"), "text/css"],
};
http.createServer((req, res) => {
  const url = new URL(req.url, "http://x");
  if (url.pathname.startsWith("/ask-api/")) {
    const p = http.request(API + url.pathname, { method: req.method, headers: { "content-type": req.headers["content-type"] || "application/json" } }, (r) => { res.writeHead(r.statusCode, r.headers); r.pipe(res); });
    p.on("error", () => { res.writeHead(502); res.end(); });
    req.pipe(p);
    return;
  }
  const f = files[url.pathname];
  if (!f) { res.writeHead(404); res.end(); return; }
  res.writeHead(200, { "content-type": f[1], "content-security-policy": "default-src 'self'; script-src 'self' 'unsafe-inline'; style-src 'self' 'unsafe-inline'; connect-src 'self'" });
  res.end(fs.readFileSync(f[0]));
}).listen(18111, "127.0.0.1", () => console.log("harness on http://127.0.0.1:18111"));
