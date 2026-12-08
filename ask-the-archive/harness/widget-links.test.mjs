// Node unit tests for the widget's link rules (round 8b review). Run: node --test harness/widget-links.test.mjs
import { test } from "node:test";
import assert from "node:assert/strict";
import { safeLink, stripSlug } from "../../theme-components/ask-the-archive/javascripts/discourse/lib/aa-ask-ui.js";

const O = "https://forum.test";
const cases = [
  // [link in the response, link followed (null = shown as plain text)]
  ["https://forum.test/t/7066/1", "https://forum.test/t/7066/1"],
  ["/t/7066/1", "https://forum.test/t/7066/1"],
  ["https://forum.test/t/heverby-post-the-name-and-number/7066/1", "https://forum.test/t/7066/1"],
  ["https://forum.test/t/7066/1/", "https://forum.test/t/7066/1"],
  ["https://forum.test/t/7066/4?u=x#reply", "https://forum.test/t/7066/4"],
  ["https://forum.test/t/12/34", "https://forum.test/t/12/34"],
  ["https://forum.test/t/some-member-title/7066", "https://forum.test/t/7066/1"],
  ["https://forum.test/t/some-member-title/7066/", "https://forum.test/t/7066/1"],
  ["https://forum.test/t/7066", "https://forum.test/t/7066/1"],
  ["https://forum.test/t/some-member-title", null],
  ["https://forum.test/t/a/b/7066/1", null],
  ["https://forum.test/t/7066/1/print", null],
  ["https://forum.test/u/some_member", null],
  ["https://forum.test/", null],
  ["https://evil.example/t/7066/1", null],
  ["javascript:alert(1)", null],
  ["//evil.example/t/7066/1", null],
];

for (const [given, want] of cases)
  test(`safeLink ${JSON.stringify(given)} -> ${want}`, () => assert.equal(safeLink(given, O), want));

test("stripSlug never returns a path with a slug", () => {
  for (const p of ["/t/a-title/1/2", "/t/a-title/1", "/t/1", "/t/a-title", "/t/x/y/1/2"]) {
    const r = stripSlug(p);
    assert.ok(r === null || /^\/t\/\d+\/\d+$/.test(r), `${p} -> ${r}`);
  }
});
