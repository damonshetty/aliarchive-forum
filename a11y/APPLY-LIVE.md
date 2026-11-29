# Applying the accessibility and content fix pack to the live forum

Nothing in this PR has been applied to the live server. Every step below is for the forum owner to run, in order, after review.
Each step lists its rollback. Steps 1–3 are code/config (step 2 waits for topic 18's `[DATE]`); steps 4–5 edit posts and need a human read-through first.

## 0. Before you start
1. Take a full backup: Admin → Backups → **Backup** (or on the server: `cd /var/discourse && ./launcher enter app` then `discourse backup`).
   Wait for it to finish and download it. The restore drill in `ops/restore-drill/` can prove it restores.
2. Have an admin API key in `.apikey-theme` (it is gitignored; never commit it).

## 1. Main theme (theme id 2): CSS + JS fixes
What changes: `theme/common/common.scss` (block "Round 18: accessibility fix pack"), new
`theme/javascripts/discourse/lib/aa-a11y-fixes.js` and `theme/javascripts/discourse/api-initializers/aa-a11y.js`.

Apply (the existing script exports the live theme first, then uploads):
```bash
git checkout fix/a11y-content-pack && ./deploy_theme.sh pre-a11y
```
Check: Admin → Customize → Themes → Ali Archive shows no red error banner; hard-refresh `/tos` and `/guidelines`.

Rollback: re-import the export the script saved:
```bash
curl -s -H "Api-Key: $(cat .apikey-theme)" -H "Api-Username: aa_admin" \
  -F "theme=@backups/theme/theme2-pre-pre-a11y.zip;type=application/zip" -F theme_id=2 \
  https://<forum-host>/admin/themes/import.json
```

## 2. One guidelines page everywhere (before the footer)
Problem (reproduced): the header/tab `/guidelines` (and `/faq`, and the link Discourse puts in flag dialogs) shows the
**private** topic 4 because `guidelines_topic_id = 4`, while the footer links the public Community Guidelines topic 18.

**Do not do this step until topic 18 is final:** its `[DATE]` placeholder (and any other placeholder in it) must be
filled in first, because this setting makes topic 18 the page behind `/guidelines`, `/faq` and every flag dialog.
Check: `curl -s https://<forum-host>/t/18.json | grep -c '\[DATE\]'` prints `0`.

Apply: Admin → Settings → search `guidelines topic id` → set **18** → Save.
(Console alternative: `SiteSetting.guidelines_topic_id = 18`.) Leave `faq_url` empty.
Check: `/guidelines`, `/faq` and the footer link all show the Community Guidelines (topic 18) text; open a flag dialog on any
post and follow its guidelines link.
Rollback: set it back to **4**.

## 3. Legal footer (theme id 1, field common → footer)
What changes: the footer becomes `<aside aria-label="Legal information">` with a labelled `<nav>` and a real list, moved out of
inline styles into the theme CSS, and "Community Guidelines" now points at `/guidelines` (which step 2 has made show topic 18).
The source of truth is now `theme-components/legal-footer/common/footer.html`.

Apply: Admin → Customize → Themes → (theme 1) → Edit CSS/HTML → Common → **Footer**, replace the content with
`theme-components/legal-footer/common/footer.html`, Save. Or by API:
```bash
python3 - <<'PY'
import json, os, urllib.request
html = open("theme-components/legal-footer/common/footer.html").read()
body = json.dumps({"theme": {"theme_fields": [{"name": "footer", "target": "common", "value": html}]}}).encode()
req = urllib.request.Request("https://<forum-host>/admin/themes/1.json", data=body, method="PUT",
  headers={"Api-Key": open(".apikey-theme").read().strip(), "Api-Username": "aa_admin", "Content-Type": "application/json"})
print(urllib.request.urlopen(req).status)
PY
```
Rollback: put back `a11y/rollback/theme1-footer-before.html` the same way (the literal `\n` in that file are newlines).

Order matters: do step 1 before this step, because the new footer relies on the `.aa-legal-footer` styles in step 1, and step 2
before this step, because the new footer links `/guidelines`, which shows the **private** topic 4 until step 2 is done.
If topic 18 is not final yet, stop after step 1 and do steps 2–3 together later.

## 4. Image alt text on 63 topic title cards (post edits)
Diff: `a11y/drafts/alt-text.diff`. Each edit only changes the alt text, for example
`![tile-72.jpg|600x400]` → `![Title card: Start here: welcome to Ali Archive|600x400]`.
```bash
cd a11y
python3 apply_alt_text.py                       # offline dry run: checks and lists the 63 edits, no network
python3 apply_alt_text.py --online              # read-only: fetches each post via GET /posts/<id>.json (no key), reports which still apply
AA_BASE=https://<forum-host> AA_API_KEY=… AA_API_USER=system python3 apply_alt_text.py --apply
```
`--apply` saves each post's current raw to `a11y/rollback/alt-text-raws/` (gitignored) before editing it, and skips posts whose
old alt has gone. The script makes one call every 2 seconds (a GET and a PUT per post, so about 4 s a post) and edits show as
"edited by system" with reason "Accessibility: descriptive image alt text". It only rewrites alt text outside code and quotes.
Exit codes: `0` done; `2` stopped (a 404, a redirect, any other HTTP or network error, a non-JSON answer, or a 429 still
there after 5 retries; it prints "edited N, skipped N, not done N" and the posts already edited keep their rollback raws);
`3` nothing changed (every post skipped). Redirects are never followed, so the key can't be sent to another host. A 429 is
retried honouring Retry-After (or 2, 4, 8 … s), at most 60 s per wait. If the key's user is redirected (for example to fill
in a required user field), use a key for a user who isn't, such as `system`.
Rollback: `AA_BASE=… AA_API_KEY=… python3 apply_alt_text.py --rollback`.

## 4b. A visible title (h1) on /tos, /privacy and /guidelines for no-JS visitors (post edits) — needs the owner's yes
Why: the theme JS adds the h1 for members (step 1), but search engines and no-JS visitors get core Discourse's crawler page,
which has no h1 (axe `page-has-heading-one`, review S3). A theme can't reach that template; a first line `# Title` in the post can.
What: `drafts/static-page-h1.json`: post 16 (topic 15) `# Terms of Service`, post 17 (topic 16) `# Privacy Policy`,
post 19 (topic 18) `# Community Guidelines` (do topic 18 only together with step 2). The audit simulates exactly this edit.
Apply: edit each post, add the line at the very top, save. In the app view the theme then shows that h1 instead of adding one.
Check: `curl -s -A "AliArchiveReviewBot/1.0 (+read-only review)" https://<forum-host>/tos | grep -c '<h1'` prints at least `1`.
Rollback: remove the line (or restore the previous revision from the post's edit history).

## 5. Online Safety risk assessment (topic 20) — needs the owner first
Draft: `a11y/drafts/topic-20-online-safety.md`; diff against live: `a11y/drafts/topic-20.diff`.
**Do not apply until** the three `[TO ASSESS]` rows (CSAM URLs; encouraging or assisting suicide and serious self-harm;
cyberflashing) are filled in and the legal placeholders ([OPERATOR NAME], address, ICO number, time limits) are completed.
Those were deliberately left untouched.
Apply: edit topic 20's first post, paste the finished draft, edit reason "Updated for Ofcom guidance of 25 June 2026".
Rollback: paste `a11y/rollback/topic-20-post-1-before.md` (the live text on 28 Nov 2026), or use the post's revision history.

## 6. Verify (read-only)
```bash
cd a11y && npm ci
node audit.mjs https://aliarchive.org work/live-after-app && python3 summarise.py work/live-after-app/results.json
node audit.mjs https://aliarchive.org work/live-after-crawler --ua "AliArchiveReviewBot/1.0 (+read-only review)" \
  && python3 summarise.py work/live-after-crawler/results.json
node lh-a11y.mjs work/live-lh.json      # the "before" columns are now the live site
```
Expected: the same results as `evidence/after-app` and `evidence/after-crawler`; anything else means a step didn't apply.
After the live pages change, refresh CI's local copy (read-only GETs) and re-record the crawler baseline in the same PR:
`node snapshot.mjs snapshots && node local-axe.mjs work/ci` (CI itself never contacts the live site).
