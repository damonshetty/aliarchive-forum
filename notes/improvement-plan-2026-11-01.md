# Ali Archive – improvement plan and test findings (1 Nov 2026, 01:30–03:10 UK)

Everything here was read-only against the preview site (https://SERVER_IP_DASHED.sslip.io).
**Nothing live was changed. Every item marked [NEEDS THE OWNER'S YES] is a live change and must wait for the owner.**

## 1. Test results

### Links (topics /t/64–105, plus all other topics)
- 575 links checked across 85 topics (`content/linkcheck.py`, results in `linkcheck.json`).
- **All internal links work.** The first pass hit Discourse's rate limiter (429); a slow re-check of the 68 internal URLs returned 200 for all of them (`notes/linkcheck-internal-2026-11-01.txt`).
- External links that failed for an automated checker, inside /t/64–105:
  - `boxrec.com/en/box-pro/180` (403, used on ~25 topics): BoxRec blocks bots. It works in a normal browser. No action needed.
  - `nytimes.com/1974/10/27/...foreman-hits-220...` (403, /t/103–105): the NYT blocks bots. It works in a browser.
- External links that failed **outside** 64–105 (older topics, worth a manual look):
  - `espn.com/espn/news/story?id=2162476` – **404** on /t/60. Probably dead; find an archived or replacement source.
  - `news.bbc.co.uk/sport2/hi/boxing/6267397.stm` – 500 on /t/42 (old BBC URL; check in a browser).
  - `http://celebrity-photos.com` – 500 on /t/51 and /t/55 (photo credit link; check that the credit is still valid).
  - `ilga.gov` resolutions on /t/61 – connection errors (site may be down or blocking).
  - `http://ask.discourse.com` – 500 on /t/6 (default Discourse welcome text; can be removed).

### Lighthouse (`perf/2026-11-01/*.json`)
| Page | Perf | A11y | Best pr. | SEO | LCP | TBT | CLS |
|---|---|---|---|---|---|---|---|
| Home, mobile | 69 | 100 | 100 | 69* | 1.0 s | 2,410 ms | 0.005 |
| Home, desktop | 88 | 100 | 100 | 69* | 0.5 s | 210 ms | 0.114 |
| Guess the Weight /t/103, mobile | 73 | 97 | 100 | 69* | 1.1 s | 1,050 ms | 0 |

\*SEO is 69 only because the site is deliberately noindex (`is-crawlable` fails). It should jump once indexing is switched on at launch.

- The bottleneck is **Total Blocking Time on mobile**, i.e. JavaScript. The largest unused bundles are Discourse core (~250 KB unused), and the **chat plugin (~52 KB unused on every page)**.
- Desktop CLS of 0.114 is just over the "good" line (0.1); worth finding which element shifts (probably the hero/banner while fonts load).

### JS errors in quiz and game components
- Loaded /t/81–87, 99–104, 68, 98 at mobile and desktop sizes in a real (non-crawler) browser and clicked the first buttons.
- **No JavaScript errors and no console errors on any page.** Quizzes and games start and respond to clicks.
- **Important lesson:** a browser whose user agent contains "bot" (or "HeadlessChrome") gets Discourse's **crawler page**, a plain HTML version with no JavaScript, so the games show "Loading the scale…". That is fine for real crawlers, but it means:
  - our own JS tests must use a normal browser user agent, and
  - to keep test visits out of analytics we can't rely on a "bot" UA alone for JS tests. Instead, tag them with a query string (e.g. `?aa_qa=1`) or a cookie that the analytics snippet ignores, and test the live counter only via its excluded path.

### Accessibility
- Home: 100 on mobile and desktop.
- /t/103 is 97. Two small issues:
  1. The "browse all categories / view latest topics" link under Suggested Topics relies on colour alone. **Fix drafted** in `theme/common/common.scss` (underline). [NEEDS THE OWNER'S YES to deploy]
  2. Discourse's own post-date link has `aria-label="5 days ago"` but shows a date. This is core Discourse, so leave it.
- The games already have aria-labels on the sound button, slider, scale and result grids, and no images are missing alt text.

## 2. Data checks against Wikipedia

### weighins.csv (`notes/verify_weighins.py`, output in `notes/weighins-verify-2026-11-01.txt`)
- All **57 Wikipedia-sourced rows match** the current Wikipedia fight-article infoboxes (fractions such as 192+1/2 = 192.5 included; Fight of the Century and Liston II checked by hand). **No mismatches.**
- Row 47 (Foreman 1974) uses the NYT archive, not Wikipedia, as intended.
- The 3 excluded fights stay excluded, for the same reasons (Robinson 1961: implausible 173/171 lb infobox; LaMar Clark 1961: no fight article with weights; Cooper 1966: infobox copies the 1963 weights). We need an official or licensed second source (e.g. newspaper archive) before adding them. **Don't guess.**

### Quiz data (90 questions in content/quizzes.json)
- Fight-record questions (dates, venues, methods, record-after) are generated from `ali-fight-record.csv`, and a spot check of all "record after fight N" answers is arithmetically consistent.
- "Opponents fought more than once = 9" matches the record CSV (Frazier, Norton, Liston, Spinks, Cooper, Patterson, Chuvalo, Quarry, Bugner).
- Shavers 1977: 225 vs 211 lb, so "roughly 15 lb" is fine (14 lb).
- Lyle 1975: Wikipedia says Ali was "behind on 2 of the 3 scorecards", which matches.
- **Wepner open question resolved:** the Wikipedia fight article's infobox now says "won via 15th round TKO". This matches our record (TKO), so no change is needed.
- Wording to soften (not wrong, but Wikipedia hedges it): "Which film did the Ali vs Wepner fight inspire? Rocky". Wikipedia says Stallone also cited other inspirations and Wepner got a settlement. Suggest "is widely credited with inspiring". [NEEDS THE OWNER'S YES to change the live quiz]
- Minor inconsistency inherited from Wikipedia: some Las Vegas fights say "Winchester, Nevada", while the Holmes fight says "Paradise, Nevada". Both are correct (Las Vegas Strip townships), but a quiz-taker might find it odd. Could add "(Las Vegas)" to the answer text.
- Unverified claim worth checking before launch: /t/89 title "Mildenberger … the first southpaw challenger". Confirm it in the Wikipedia article or reword.

## 3. SEO
- 8 of the 42 topic titles in /t/64–105 are over 60 characters on their own. In addition, Discourse adds " - Category - Ali Archive" to every `<title>`, so most topics end up over 60 in search results. The over-length ones: /t/65 (75), /t/87 (67), /t/76 (65), /t/93 (65), /t/94 (65), /t/89 (62), /t/90 (62), /t/79 (61). Full list in `notes/titles-64-105.json`.
  Suggested shorter titles [NEEDS THE OWNER'S YES]:
  - /t/65 → "The Exile: Ali, the draft and Clay v. United States" (50)
  - /t/87 → "Ali quizzes: 10, 20 and 30 questions" (36)
  - /t/76 → "Ali vs Joe Bugner I & II (1973, 1975)" (37)
  - /t/93 → "Ali vs Bob Foster (1972): the light-heavyweight steps up" (56)
  - /t/94 → "Ali vs Jean-Pierre Coopman (1976) in Puerto Rico" (48)
  - /t/89 → "Ali vs Karl Mildenberger (1966)" (31) until the southpaw claim is checked
  - /t/90 → "Ali vs Jimmy Ellis (1971): Dundee in the other corner" (53)
  - /t/79 → "Ali vs Earnie Shavers (1977): the last-round rally" (50)
- Sitemap: `/sitemap.xml` returns 200 (Discourse generates and updates it automatically, so it stays in sync). robots.txt is Discourse's default. The noindex (via the hidden site setting) is working. At launch, switch indexing on and submit the sitemap to Google Search Console and Bing. [NEEDS THE OWNER'S YES]

## 4. Ranked ideas (value ÷ effort, highest first)

| # | Idea | Value | Effort | Live change? |
|---|---|---|---|---|
| 1 | **Turn off chat** if we don't plan to use it at launch: about 52 KB less JS on every page, which helps mobile TBT | High | 1 setting | [NEEDS THE OWNER'S YES] |
| 2 | **Launch blockers** (below): email (Brevo), DNS, legal names, Google/Apple sign-in, revoke admin API keys, indexing on | Essential | Medium | [NEEDS THE OWNER'S YES], each one |
| 3 | Shorten the 8 long titles (list above) | Medium | 10 min | [NEEDS THE OWNER'S YES] |
| 4 | Deploy the drafted a11y underline fix (gets /t/103 to 100) | Low–med | 1 min in the next theme upload | [NEEDS THE OWNER'S YES] |
| 5 | Cloudflare (free) in front of Hetzner after the DNS move: caching plus edge HTTP/3, faster for UK and US fans | High | Medium | [NEEDS THE OWNER'S YES] |
| 6 | **Weekly "Ali Archive Challenge" topic**: one quiz, one Fight of the Day and one weigh-in, with users posting grids and answers (drives replies and return visits) | High | Low | [NEEDS THE OWNER'S YES] |
| 7 | Discourse **badges for games** (e.g. "Perfect 10" quiz, "Scale Reader" weigh-in): needs a trusted way to record scores, which means a small plugin or a reply-based honour system; Discourse's auto badges work off posts and likes | Medium | Medium–high | [NEEDS THE OWNER'S YES] |
| 8 | Fix or replace dead external sources (ESPN /t/60, BBC /t/42, celebrity-photos credit /t/51 & /t/55, ilga.gov /t/61), and remove the ask.discourse.com link (/t/6) | Medium (trust) | Low | [NEEDS THE OWNER'S YES] |
| 9 | Find the desktop CLS source (0.114) and reserve space for it | Low–med | Low | [NEEDS THE OWNER'S YES] for the theme |
| 10 | Analytics hygiene for when a counter is added: exclude UAs containing "bot", **plus** a `aa_qa` cookie/query flag for our JS tests (which can't use a bot UA), a per-IP throttle (e.g. 100 hits/10 min) and a second tracker to cross-check. Prefer a privacy-friendly, cookieless counter (e.g. Plausible or self-hosted Umami), which also keeps the ICO/cookie banner simple | High (honest stats) | Low–med | [NEEDS THE OWNER'S YES] |
| 11 | Source the 3 missing weigh-ins from a licensed newspaper archive (e.g. via the British Library or Newspapers.com), then add them | Low | Medium | [NEEDS THE OWNER'S YES] |
| 12 | Soften the "Rocky" wording; add "(Las Vegas)" to the Winchester/Paradise answers | Low | Low | [NEEDS THE OWNER'S YES] |
| 13 | Answers can be read from the page code: acceptable for a fan site, but a "no peeking" honour note on leaderboards (if any) | Low | Low | – |

### Launch blockers (all need the owner)
1. **Email (Brevo):** SMTP for sign-up confirmations and password resets. Without it, nobody can register. [NEEDS THE OWNER'S YES and his Brevo account]
2. **DNS (123 Reg):** point aliarchive.org at the Hetzner IP, rebuild with the new hostname plus Let's Encrypt, and add SPF/DKIM/DMARC for Brevo. [NEEDS THE OWNER'S YES]
3. **Legal names and contact:** the privacy and terms placeholders still need a controller name and contact email (without the owner's personal name on public pages; a role address such as contact@aliarchive.org works). ICO registration is deferred.
4. **Google and Apple sign-in:** both need developer-console apps under the final domain, so do them after DNS. [NEEDS THE OWNER'S YES]
5. **Revoke the admin API keys** used for building, and rotate the SSH access the bot uses, right before launch.
6. **Indexing on:** turn off the hidden-site/noindex setting, switch approval-only off if wanted, and submit the sitemap.

## 5. Process lessons adopted (from Carp Directory's notes)
- Back up the database before any deploy, copy it to the owner's PC, and verify it with a SHA-256 hash.
- Push to GitHub before deploying. (The token was renewed and checked today.)
- Never bulk-edit outside /workspace/aliarchive.
- Test browsers: as above, a "bot" UA gets the crawler view, so JS tests use a normal UA plus a QA flag that analytics ignores.

## 6. Done live on 1 Nov 2026, ~02:01–02:10 UK (approved by the owner; chat and launch blockers left alone)
- Full backup first: `ali-archive-2026-11-01-020125-…tar.gz` (server + box, SHA-256 796cffc5…e860 matches). Theme export before the upload: `backups/theme/theme2-pre-r12-2026-11-01.zip`.
- 8 titles shortened (all ≤ 60). The before titles are in `notes/titles-before-2026-11-01.json`.
- Links: BBC quotes page → web.archive.org copy; "What's my name?" now cites Wikipedia's Ali vs Terrell article (the BBC page doesn't contain that quote); ilga.gov resolutions → web.archive.org copies; ESPN/AP (no archive anywhere) removed, along with the two facts only it supported ("about eight years", "close to me as my brother"); photo credits now match Commons exactly, with celebrity-photos.com as plain text (not a link); ask.discourse.com line removed from the system welcome topic.
- Mildenberger: Wikipedia confirms "first southpaw to fight for the world heavyweight title", so the claim stays.
- Rocky question → "widely credited with inspiring" (quizzes.json, quizgen.py, quizdata.js; deployed).
- A11y underline CSS deployed. All edits stay owned by AliArchive, with revisions hidden (public version shows 1). Script: `notes/r12_fixes.py`.
- Not changed: /t/77's title "the fight that inspired Rocky" (it could also say "widely credited", which needs the owner's yes).
- 02:10 UK: /t/77 title 'Ali vs Chuck Wepner (1975): the fight that inspired Rocky' -> 'Ali vs Wepner (1975): widely credited with inspiring Rocky'; body line now 'widely credited with inspiring'. No lawsuit mention existed, none added. (the owner approved.)
