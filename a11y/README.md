# Accessibility and content fix pack (WCAG 2.2 AA)

Fixes for the issues raised in an external accessibility, mobile and Online Safety Act review of the forum.
Every issue was **reproduced on the live site first** (read-only page loads), fixed in theme source, then re-tested
with the fix applied, at 320 px, 375 px and 1280 px, in both the JavaScript app and Discourse's no-JS crawler view.
Nothing has been applied to the live forum; `APPLY-LIVE.md` has the exact steps and the rollback for each.

## Architecture
```
theme/common/common.scss                     CSS fixes (block "Round 18: accessibility fix pack")
theme/javascripts/discourse/lib/aa-a11y-fixes.js       pure DOM helpers (testable without Ember)
theme/javascripts/discourse/api-initializers/aa-a11y.js  runs them on every page change
theme-components/legal-footer/               source of truth for the legal footer (was only on the server)
a11y/drafts/                                 post/text changes as drafts + diffs (not applied)
a11y/audit.mjs                               Playwright + axe-core audit, DOM checks, screenshots; --after injects the PR's fixes
a11y/lh-a11y.mjs                             Lighthouse 13 accessibility score, snapshot mode, before vs after
a11y/local-discourse.sh                      throwaway empty Discourse in Docker to prove the theme installs and compiles
a11y/apply_alt_text.py                       dry-run-by-default post editor with save-and-rollback
```
The "after" audit loads each live page, then injects only what this PR ships (the CSS block, the new footer HTML, the JS
helpers and the drafted alt text) before running axe and Lighthouse. Analytics hosts are blocked during audits.

## Issues, cause and fix
| # | Issue (review ref) | Reproduced | Cause | Fix |
|---|---|---|---|---|
| 1 | Active legal tab gold text on gold (M1) | crawler view: `rgb(212,165,55)` on the same, 1:1 | core `body.crawler a { color: tertiary }` beats the pill style | active pill colour forced in both views |
| 2 | Sideways scroll at 320/375 (M2) | `scrollWidth` 461 at 320 and 375 on /guidelines, /tos, /privacy | the 4-tab strip doesn't wrap | `.nav-pills { flex-wrap: wrap }` |
| 3 | 3 /about avatars without alt (M3) | crawler view only; app view has alt | core crawler ERB | can't be fixed in a theme; in the upstream draft |
| 4 | Timestamps #666 on #121212 | `.post-time` #666 on #121212 (about 3.3:1) in crawler view; category list rgb(89,89,89) in app | core grey | `var(--primary-high)` |
| 5 | Invalid list/role markup on tab strip | `listitem` ×4, `aria-allowed-role` | `<ul role="navigation">` | JS wraps the list in `<nav aria-label="Site information">`, removes the role, adds `aria-current` |
| 6 | No h1 on static pages | `page-has-heading-one` | Discourse renders none | JS adds a visible h1 from the active tab |
| 7 | Topic image alt is a filename | 63 posts, e.g. `tile-game_heavier.webp` | upload default | drafted alt "Title card: <topic title>" for all 63 (`drafts/alt-text.diff`) |
| 8 | Legal footer outside a landmark | `region` | bare `<div>` | `<aside aria-label="Legal information">` + labelled `<nav>` + real list (an aside, because the theme already renders the page's one `contentinfo`) |
| + | Links in text only told apart by colour | `link-in-text-block` on legal and about pages | | underline body links |
| + | Badges / footer links under 24 px | `target-size` | | min-height 24 px and spacing |
| C1 | Risk assessment cites old Ofcom guidance | topic 20 says "Dec 2024" and "17 priority illegal harms" | | `drafts/topic-20-online-safety.md`, checked against Ofcom's own pages; differences flagged in `drafts/OFCOM-CHECK.md` |
| C2 | Two different "guidelines" | `/guidelines` (header, `/faq`, flag dialogs) shows private topic 4; the footer links topic 18 | `guidelines_topic_id = 4` | set it to 18 and point the footer at `/guidelines` |

## Results
Lighthouse accessibility (snapshot, live page with vs without this PR's changes):

| Page | Mobile before → after | Desktop before → after |
|---|---|---|
| /tos, /guidelines, /privacy | 93 → 100 | 93 → 100 |
| /about | 96 → 100 | 96 → 100 |
| /categories | 95 → 98 | 93 → 100 |
| topic 104 | 97 → 100 | 97 → 100 |
| home | 100 → 100 | 100 → 100 |

axe-core 4 (WCAG 2.0–2.2 A/AA + best practice), app view, after: only these remain:
- `region` ×2: core skip-links container and the home-logo plugin outlet.
- `aria-allowed-role` ×30 on topic lists: `a[role=img]` from the third-party Topic List Thumbnails component.
- `heading-order` ×1 on /categories at mobile widths: core markup.

Crawler view, after: tab contrast, sideways scroll, timestamp contrast and the footer landmark are fixed. Six rules come
from core no-JS templates that a theme can't reach (listitem, aria-allowed-role, landmark-unique, page-has-heading-one,
about image-alt, empty-table-header). They are written up in `UPSTREAM-DISCOURSE-DRAFT.md`, which has not been posted.

Install test: the theme and the footer component were imported into a throwaway empty Discourse 2026.11.0 in Docker
(`local-discourse.sh up` → `install-themes.py` → `local-check.mjs` → `down`). No theme field errors, no JS page errors,
`/guidelines` got its h1 and `<nav data-aa-pills>` with `aria-current`, the footer `<aside>` rendered, and there was no sideways scroll at 320 px.

Speed budget: theme CSS gzip is 5,389 bytes against a 5,500 byte budget, and JS 15,157 against 16,500 (`ops/speed-budget/`). Both pass.

Evidence: `evidence/{before,after}-{app,crawler}/` (screenshots of tos, guidelines, about, topic 104 and categories at
desktop/m375/m320, plus axe JSON), `evidence/lighthouse-a11y.json`, `evidence/local-discourse/`.

## How to run
```bash
cd a11y && npm ci && npx playwright install chromium
node audit.mjs https://aliarchive.org work/before                 # app view
node audit.mjs https://aliarchive.org work/after --after          # with this PR's fixes injected
node audit.mjs https://aliarchive.org work/crawler --ua "ReviewBot/1.0" --after   # crawler view
python3 summarise.py work/after/results.json
node lh-a11y.mjs work/lh.json                                     # needs lighthouse 13 installed globally
./local-discourse.sh up && python3 install-themes.py && node local-check.mjs && ./local-discourse.sh down
```
The local Discourse is empty, bound to 127.0.0.1, and `down` deletes it and its API key. No forum data is used.

## Tech
Discourse theme (SCSS, Ember api-initializer), Playwright, axe-core 4, Lighthouse 13 (user-flow snapshot API),
Docker (discourse_docker launcher), Python.
