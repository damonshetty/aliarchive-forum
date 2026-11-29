# Ali Archive Analytics Consent (GA4)

A small Discourse theme component, kept in this repo, that shows a UK-style cookie
banner and loads Google Analytics 4 (`G-6GDQ93SPC9`) only after the visitor presses
Accept. Nothing here has been applied to the live forum. The exact live steps are
in `APPLY-LIVE.md` and need the owner's yes first.

## Why a theme component, not Discourse's built-in GA setting

Discourse's built-in setting (`ga_universal_tracking_code` + `ga_version = v4_gtag`)
prints a `<script src="https://www.googletagmanager.com/gtag/js">` tag in the page
head as soon as the setting is filled in. That happens before any theme JavaScript
runs, so a banner cannot stop it. On the throwaway test instance this loaded gtag.js
and sent a collect hit on the first visit, with no consent prompt and no Consent
Mode defaults (see `evidence/final/5-builtin-setting.json`).

The official "Discourse Cookie Consent Banner" (Osano) is also a poor fit: Discourse
themselves warn it is probably not enough for GDPR, it pulls in a third-party
consent script, and it cannot intercept that built-in head tag either.

So this component is the whole implementation: banner, memory of the choice, and
the Google tag, in one place, with no third-party CMP and no use of the built-in
setting. **Leave `ga_universal_tracking_code` empty on live.**

## Full block, not "advanced" Consent Mode

PECR treats analytics cookies as non-essential. The ICO's expected standard is
that nothing from the analytics provider runs until the visitor has opted in.

"Advanced" Consent Mode still loads gtag.js up front, with storage denied, and
Google may send cookieless pings used for modelled conversions. That is a weaker
position under UK PECR, and it costs a script download on every first visit.

This component therefore uses a **full block**:

- Before a choice, and after Reject: no request to any `google*` host, no
  `dataLayer`, no `gtag` function, no `_ga` cookies, no script tag.
- On Accept: gtag.js is loaded, Consent Mode v2 defaults are set to denied for
  `analytics_storage`, `ad_storage`, `ad_user_data` and `ad_personalization`, then
  only `analytics_storage` is granted. The three advertising signals stay denied
  for good, because the banner only asks about analytics and we do not run ads.
- The config also sets `allow_google_signals: false` and
  `allow_ad_personalization_signals: false`.
- The choice is stored in `localStorage` key `aa_consent_v1` for 365 days (theme
  setting, adjustable). Accept and Reject are remembered. "Cookie settings" in
  the footer (and any `#cookie-settings` link) reopens the banner so the visitor
  can change their mind. Withdrawing deletes the `_ga` cookies and stops further
  hits.

Anonymous visitors and logged-in users both see the banner.

## Page views on Discourse's single-page navigation

Discourse changes the URL with the History API rather than doing a full page
load. GA4 "enhanced measurement" already sends a `page_view` on load and on
every `pushState` / `replaceState` / `popstate`. That cannot be turned off with
`send_page_view: false` in the tag (confirmed against this property; see
`experiments/`). Sending our own `page_view` events as well counted every view
twice.

So the component does **not** send page views itself. In the Google Analytics
admin, leave Enhanced measurement on, including **Page changes based on browser
history events**.

Private and token URLs, and search results (`/search`, `/u/.../preferences`,
`/u/password-reset/...`, messages, admin, login, and similar — see `SKIP_PATH`
in the component) set Google's `window['ga-disable-G-6GDQ93SPC9']` switch so no
hit is sent from those pages.

Known limit, tested in `experiments/mock_referrer.py`: the first page view
*after* leaving a skipped page can still carry that page as `page_referrer`.
For search terms, we asked GA4 to redact the query parameter `q`. That was not
possible: on 28 November 2026, Google Analytics admin rejected `q` as a
redaction parameter. The live legal pages therefore do not claim that search
terms are redacted in GA. The component still does not run Google Analytics on
search results or private pages. A page view just after leaving `/search?q=…`
can still carry that URL as `page_referrer`. See `APPLY-LIVE.md`.

## Content Security Policy and nginx indexing

Live CSP (read 28 Nov 2026, Europe/London), no change needed:

```
script-src 'nonce-…' 'strict-dynamic' 'wasm-unsafe-eval'
```

There is no `connect-src` restriction, and `content_security_policy_script_src`
is empty. `strict-dynamic` lets the nonce'd theme script add gtag.js without
allowing `googletagmanager.com` by name. Tests on the box showed no CSP
violations.

The nginx indexing hooks (sitemap override, topic whitelist, X-Robots-Tag) are
untouched. This is front-end only: no `app.yml` change, no rebuild.

## Performance (box test, 4-way interleaved, CPU throttled 4×, 20 samples each)

From `evidence/perf.json`, medians:

| Page | | FCP / LCP | DCL | Load | Bytes | Requests |
|---|---|---:|---:|---:|---:|---:|
| Home `/` | without component | 128 ms | 1187 ms | 1195 ms | 2,340,387 | 89 |
| Home `/` | with component (pre-consent) | 126 ms | 1140 ms | 1147 ms | 2,344,458 | 91 |
| Topic 72 | without | 164 ms | 1190 ms | 1198 ms | 2,347,429 | 89 |
| Topic 72 | with (pre-consent) | 116 ms | 1137 ms | 1145 ms | 2,351,528 | 91 |

The banner does not change LCP (it is `position: fixed`). CLS is unchanged
(0.148 on the home hero, already present without the component). Cost before
consent is about 2 extra same-origin requests and roughly 4 KB. gtag.js is not
downloaded until Accept.

## Files

| Path | What it is |
|---|---|
| `component/` | The theme component (zip this to install) |
| `package/ali-archive-analytics-consent.zip` | Ready-to-install zip |
| `install_component.sh` | Test-instance helper. Do not point this at live. |
| `legal-drafts/` | Cookie notice rewrite, privacy-policy edits, global_notice text |
| `live-read/` | Cookie notice and privacy policy as they are on live today |
| `ga4_test.py` | Headless proof on the throwaway instance |
| `verify_live.py` | Post-apply check (intercepts collect hits, so they never reach Google) |
| `evidence/final/` | Screenshots, network logs, `results.json` from the passing run |
| `APPLY-LIVE.md` | Numbered apply, verify and rollback steps |

## Re-running the tests

The throwaway instance used for the passing run has been removed. To rebuild it
on the box only (never on the owner's PC, never on the live server):

1. Clone `discourse_docker` at `c89cce35`, pin Discourse to
   `452a0dadea56cb3092a2fb25b2db422adf6e45d5`.
2. Bind `127.0.0.1:18095:80`, no SSL, SMTP to a dead port.
3. Restore `backups/ali-archive-2026-11-27-175808-v2026-11-0-latest-1-20261113163304.tar.gz`.
4. Set `disable_emails=yes` and `force_https=false` immediately.
5. `./install_component.sh http://127.0.0.1:18095 <keyfile> G-6GDQ93SPC9`
6. `python3 ga4_test.py --out evidence/final`

Playwright answers every Google *collect* request with HTTP 204, so test traffic
does not reach the live property. Only the public `gtag.js` script is fetched.
