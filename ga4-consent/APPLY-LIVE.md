# Applying GA4 + consent to live — do not start without Damon's yes

No live change has been made. Do not run any of the steps below until Damon
has said yes in his own words. There is no spend and no DNS change in this
document.

Measurement ID: `G-6GDQ93SPC9`.
Do **not** fill in Discourse's `ga_universal_tracking_code` setting.

## 0. Decisions to confirm first

See the list at the end of this file (banner wording, global_notice, GA admin).
If Damon wants different banner text, change the theme-component settings after
install rather than editing the code.

## 1. Fresh backup, copied off the server

1. On the live host:

   ```bash
   ssh -i ssh/id_ed25519 -o IdentitiesOnly=yes <admin-user>@<server-ipv4> \
     'sudo docker exec app discourse backup'
   ```

2. Copy the new `ali-archive-*.tar.gz` to the box (`/workspace/aliarchive/backups/`)
   and to Damon's PC (`%USERPROFILE%\Documents\Ali-Archive`).
3. Record the SHA-256. Confirm `tar -tzf` lists `dump.sql.gz` and `uploads/`.
4. Keep this tarball until the checks in step 8 have passed.

## 2. Snapshot the current theme, legal posts and notice (rollback material)

Export these to `backups/ga4-pre-apply/` on the box (and the same folder on the PC):

1. Theme 2 zip: `GET /admin/customize/themes/2/export` (Ali Archive, with its
   child components).
2. Raw text of topic 16 (Privacy Policy) and topic 17 (Cookie Notice), e.g.
   `https://aliarchive.org/raw/16` and `/raw/17`.
3. The current `global_notice` site setting (today it says "No tracking or
   analytics", which must change in the same step as the component).
4. Confirm, read-only, that `ga_universal_tracking_code` is still empty and
   that `content_security_policy_script_src` is still empty. Do not change
   either of them.

## 3. Google Analytics admin (Damon, in the GA UI)

Do this before or immediately after the forum change; none of it touches the
server. Recommended, and needed for some of the privacy-page wording:

1. Confirm the web stream measurement ID is `G-6GDQ93SPC9` and that the stream
   URL is `https://aliarchive.org`.
2. Leave **Enhanced measurement** on, including **Page changes based on
   browser history events**. The component relies on this for Discourse's
   single-page navigation. Turning it off would under-count; adding manual
   `page_view` events as well would double-count.
3. Switch off **Google signals** if it is on (the tag already sends
   `allow_google_signals: false`).
4. Under data redaction, redact the URL query parameter `q` (search terms).
   This covers a known limit: a page view just after leaving `/search?q=…`
   can still carry that URL as `page_referrer`.
5. Choose a **data retention** period (2 months or 14 months) and write the
   chosen figure into the privacy policy when the legal text is updated.
6. Optional: filter internal / staff IP traffic; see "Decisions" below.
7. Note the contracting Google entity shown in the Analytics terms (Ireland
   or LLC) and which transfer safeguard the terms rely on, so the privacy
   policy can name them instead of a placeholder.

## 4. Install the component (no rebuild, no app.yml change, no nginx change)

The zip is `ga4-consent/package/ali-archive-analytics-consent.zip`
(SHA-256 `0ddb5949206bfab546048aed703f6c7c3451b8bb037a67f98548fadf13645410`
when built from this tree). If the component files have changed, rebuild it:

```bash
cd /workspace/aliarchive/ga4-consent/component
python3 -c "import shutil; shutil.make_archive('../package/ali-archive-analytics-consent','zip','.')"
sha256sum ../package/ali-archive-analytics-consent.zip
```

Then, as admin on https://aliarchive.org:

1. Admin → Appearance → Themes → Install → From your device → upload the zip.
   It must install as a **component**, named "Ali Archive Analytics Consent".
2. Open the **Ali Archive** theme (id 2). Under included components, add
   "Ali Archive Analytics Consent" alongside the existing "Ali Archive Legal
   Footer" and "Topic List Thumbnails". Save.
3. Open the new component's settings and set:

   | Setting | Value |
   |---|---|
   | `measurement_id` | `G-6GDQ93SPC9` |
   | `consent_expiry_days` | `365` (or Damon's chosen figure) |
   | banner title, text, button labels, footer label | defaults, or Damon's wording |

   Leave the privacy and cookie-notice URLs at `/t/privacy-policy/16` and
   `/t/cookie-notice/17`.

4. Do **not** set `ga_universal_tracking_code`. Do **not** change
   `content_security_policy` or `content_security_policy_script_src`. Do
   **not** rebuild the container. The nginx indexing snippets stay as they are.

## 5. Update the legal pages and the site-wide notice

Same moment as the install, so the site never claims "no analytics" while the
banner is up. Operator-name placeholders stay as they are.

1. Replace the Cookie Notice (topic 17) with the text in
   `legal-drafts/cookie-notice-DRAFT.md` (set a real "Last updated" date).
2. Edit the Privacy Policy (topic 16) using the numbered changes in
   `legal-drafts/privacy-policy-CHANGES-DRAFT.md`. Fill in only the facts
   Damon has confirmed (Google entity, transfer safeguard, retention period).
   Leave `[OPERATOR NAME]`, `[CONTACT ADDRESS]` and the ICO number as they are.
3. Change `global_notice` to the proposed wording in
   `legal-drafts/global-notice-DRAFT.md`, or clear it (Damon's choice). The
   current text ("No tracking or analytics") must not remain.

## 6. What you should see immediately

- Every first-time visitor, signed out or signed in, gets the banner, with
  equally prominent Accept and Reject buttons, plus links to the privacy
  policy and cookie notice.
- A "Cookie settings" link appears in the footer on every page.
- In a fresh browser profile, the Network tab shows no request to any
  `google*`, `doubleclick` or `gstatic` host, and no `_ga` cookie, until Accept.
- After Reject, still none, and the banner stays away on reload.
- After Accept, one request for
  `https://www.googletagmanager.com/gtag/js?id=G-6GDQ93SPC9`, then collect
  requests to `https://region1.google-analytics.com/g/collect` (or
  `google-analytics.com`) with `gcs=G101` (analytics granted, ads denied),
  and `_ga` / `_ga_6GDQ93SPC9` cookies. Clicking a topic then Back should
  each add one `page_view`.
- "Cookie settings" → Reject deletes those cookies and stops further hits.

## 7. Content-Security-Policy (no change expected)

Live already sends `script-src 'nonce-…' 'strict-dynamic'`. That is enough
for the nonce'd theme script to load gtag.js. `connect-src` is not
restricted, so the collect request does not need an extra allow-list entry.

If a CSP error appears after install, do **not** loosen policy ad hoc.
Stop, go back to step 9 (rollback), and review. Adding
`https://www.googletagmanager.com` to `content_security_policy_script_src`
is usually unnecessary under `strict-dynamic`, and a later tightening of
`connect-src` would need `https://*.google-analytics.com
https://*.analytics.google.com` (GA4 often uses `region1.google-analytics.com`).

## 8. Verify from the box (does not send hits to the property)

From `/workspace/aliarchive/ga4-consent`, against live:

```bash
python3 verify_live.py https://aliarchive.org
```

This script answers Google collect requests with 204, so the run itself does
not pollute the property. It checks: no Google traffic before consent; Reject
keeps it that way; Accept loads gtag.js with this measurement ID; `_ga`
cookies appear; `gcs=G101`; withdrawing deletes the cookies.

Then, in a normal browser (optional, uses a real page view if you Accept):
open an incognito window on https://aliarchive.org, walk through Reject,
Accept, a topic click, Back, and Cookie settings. In GA Admin → DebugView,
or Realtime, a page_view should appear only after Accept.

Confirm `/sitemap.xml` and a sample indexable topic still behave as they did
(X-Robots-Tag / robots.txt unchanged). This change cannot affect them, but
it is a cheap check.

## 9. Rollback (no rebuild)

If anything is wrong:

1. Admin → Appearance → Themes → Ali Archive → remove "Ali Archive Analytics
   Consent" from the included components (or set its `measurement_id` to
   empty, or disable / delete the component). gtag.js will stop loading on
   the next page view.
2. Restore topic 16, topic 17 and `global_notice` from the copies in
   `backups/ga4-pre-apply/`.
3. Visitors who had already accepted will still have `_ga` cookies until
   they expire or they clear them. With the component gone, those cookies
   are no longer being written or used by us. There is no server-side
   leftover.
4. Only if something else on the site broke (it should not: we did not
   rebuild, and we did not change `app.yml` or nginx), restore the backup
   from step 1.

## Decisions for Damon

1. **Banner wording.** Default title: "Can we use analytics cookies?"
   Default body and button labels are in `component/settings.yml`. Equal
   prominence of Accept and Reject is fixed in the CSS (same class, same
   size, same colour).
2. **How long to remember the choice.** Default 365 days (within the
   browser's 400-day cookie cap for `_ga`).
3. **Site-wide notice.** Change the text as drafted, or clear
   `global_notice` and rely on the banner plus the footer link. The current
   "No tracking or analytics" sentence cannot stay.
4. **GA data retention** (2 or 14 months) and whether to name that period
   on the privacy page.
5. **Redact query parameter `q`** in GA admin (recommended: yes).
6. **Internal / staff IP filters** in GA admin, optional. GA4 does not have
   Universal Analytics' `anonymize_ip` flag; IP is used for coarse geo and
   then discarded. "Google signals" should stay off.
7. **Privacy-policy facts still to fill in:** the contracting Google entity,
   the transfer safeguard, the retention period. Operator name, address and
   ICO number stay as the existing placeholders until Damon decides those
   separately.
8. **When to apply.** Needs an explicit yes. Nothing in this folder has
   been pushed (the box has no GitHub login).
