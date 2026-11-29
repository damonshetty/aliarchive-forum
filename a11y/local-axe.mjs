// Runs the axe audit against the SAVED LOCAL COPY of the public pages (a11y/snapshots), never the live site.
// Usage: node local-axe.mjs <outDir>
// Writes <outDir>/results-app.json (member view at 1280/375/320 px, gated) and <outDir>/results-crawler.json (crawler view, checked
// against the recorded baseline in crawler-baseline.json). The PR's CSS, footer, drafted alt text and theme JS are injected (--after).
import { spawn } from "child_process";
import fs from "fs";
import path from "path";
import { serve } from "./serve-snapshots.mjs";

const outDir = path.resolve(process.argv[2] || "work/ci");
const here = path.dirname(new URL(import.meta.url).pathname);
const snaps = path.join(here, "snapshots");
fs.mkdirSync(outDir, { recursive: true });
const jobs = [
  { dir: "app-desktop", vp: "desktop", port: 18311, into: "app" },
  { dir: "app-m375", vp: "m375", port: 18312, into: "app" },
  { dir: "app-m320", vp: "m320", port: 18313, into: "app" },
  { dir: "crawler", vp: "desktop,m375,m320", port: 18314, into: "crawler" },
];
const merged = { app: {}, crawler: {} };
for (const j of jobs) {
  const server = await serve(path.join(snaps, j.dir), j.port);
  const sub = path.join(outDir, j.dir);
  // async spawn: the server above lives in THIS process, so it must keep running while the audit loads pages from it
  const status = await new Promise((res) => spawn("node", [path.join(here, "audit.mjs"), `http://127.0.0.1:${j.port}`, sub, "--after", "--offline", "--viewports", j.vp], { stdio: "inherit", cwd: here }).on("exit", res));
  server.close();
  if (status !== 0) { console.error(`audit failed for ${j.dir}`); process.exit(1); }
  Object.assign(merged[j.into], JSON.parse(fs.readFileSync(path.join(sub, "results.json"), "utf8")));
}
fs.writeFileSync(path.join(outDir, "results-app.json"), JSON.stringify(merged.app, null, 1));
fs.writeFileSync(path.join(outDir, "results-crawler.json"), JSON.stringify(merged.crawler, null, 1));
console.log(`wrote results-app.json (${Object.keys(merged.app).length} checks) and results-crawler.json (${Object.keys(merged.crawler).length} checks)`);
