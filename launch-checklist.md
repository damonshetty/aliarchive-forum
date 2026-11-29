# Ali Archive: launch checklist
Preview: https://SERVER_IP_DASHED.sslip.io · Updated 25 Oct 2026 · Status: **not launched**. The site is still noindex and new accounts need approval.

## Done
- [x] Full Discourse backups with uploads (latest: ali-archive-2026-10-25-005151), stored in /workspace/aliarchive/backups/. The theme is exported before every deploy. All changes are committed to git.
- [x] Content: write-ups for every notable fight (10 added this round), the record explorer, Ali in Numbers, Rivals, the Glossary, Start Here (pinned), 5 quizzes and a hub (90 questions), a life timeline, the photo archive (PD/CC with credits), and the entourage section. Every new post is owned by AliArchive.
- [x] The welcome topic is rewritten to point to Start Here, and it is no longer pinned (the original text is in backups/welcome-topic5-raw-pre.md).
- [x] The topic list uses list mode, so the tiles are no longer clipped.
- [x] SEO groundwork: short site description, an About page (extended description), keyword-rich category descriptions, descriptive topic titles, and internal links (hub, explore-more rows, anniversary strip). The sitemap is enabled and returns 200 (/sitemap.xml, /sitemap_1.xml, /sitemap_recent.xml).
- [x] Quizzes show a "Join to post your score" prompt to logged-out users only.
- [x] Performance: quiz and explorer data load on demand and only on the pages that use them (theme JS went from 45 KB to 16 KB raw). The logos are now right-sized WebP. CSS and JS are served with brotli and one-year immutable caching. HTML is not cached, which is normal for Discourse.
- [x] Link check: 510 links across 78 topics. No internal links are broken. Two external links were fixed (Snopes, Wikimedia Commons). See linkcheck.json.

## Keep until launch day (do not change yet)
- [ ] **noindex**: allow_index_in_robots_txt=false. Every page sends `X-Robots-Tag: noindex, nofollow`. robots.txt disallows `*` and allows googlebot only so that Google can see the noindex tag.
- [ ] **Approval-only signups**: must_approve_users=true.

## Blocked: needs the owner (not done by the bot)
- [ ] **Domain and DNS**: point aliarchive.org to the server, run a Discourse rebuild with the new hostname, and set up HTTPS (Let's Encrypt).
- [ ] **Email**: SMTP provider plus SPF, DKIM and DMARC records. disable_emails is currently "non-staff", and the yellow "Outgoing email has been disabled" banner shows until this is fixed. Signups and password resets depend on email.
- [ ] **legal@aliarchive.org must work once the domain and email are live.** It is the takedown and counter-notice contact in the Copyright & Takedown Policy (/t/19), and people without an account can only reach us that way. Send a test email before launch.
- [ ] **Legal names**: company_name, governing_law, city_for_disputes and contact_email are empty. Fill them in and review the ToS and Privacy pages.
- [ ] **Google / Apple login**: needs OAuth client IDs (Google Cloud console; Apple Developer account). Optional for launch.
- [ ] **Revoke or rotate the API key** used for building (aa_admin), and remove the bot SSH key from the server after launch.
- [ ] **Turn indexing on**: set allow_index_in_robots_txt=true, then submit the sitemap in Google Search Console and Bing Webmaster Tools.
- [ ] **Chat plugin**: disable it if it isn't wanted. That saves about 53 KB of JS and removes the "General" channel from the sidebar.
- [ ] **CDN** (see below).
- [ ] **Wepner result**: our record says TKO; Wikipedia's fight article says KO. Pick one.
- [ ] Take a final backup and download it off-server before switching DNS.

- [ ] **Quiz league: APPROVED for after launch** (the owner, 3 Nov 2026). Run month 1 by hand as a staff topic with a poll, with no prizes and no paid entry, as in notes/r13/quiz-league-proposal.md. Only consider a plugin if more than about 30 people take part.

## CDN decision
- **Now:** a single Hetzner server with brotli and immutable caching. For a UK/EU audience at preview scale, LCP is already 0.3–0.5 s on desktop and about 1.0–1.2 s on simulated mobile, so a CDN would not change the scores much.
- **Option A (recommended at launch):** put Cloudflare (free plan) in front of the domain as a proxy. You get edge caching of /assets and /uploads, DDoS protection and HTTP/3. You must set Cloudflare's "Rocket Loader" off and bypass the cache for /message-bus.
- **Option B:** set Discourse's `cdn_url` and `s3_cdn_url` with a pull CDN such as BunnyCDN (about $1/month at this scale). This needs DNS work.
- Both options need the domain/DNS step first, so the decision is for the owner.

## Lighthouse (before → after, simulated)
| Page | Perf mobile | Perf desktop | TBT mobile |
|---|---|---|---|
| Home | 72 → 71 | 89 → 86 | 1,350 → 1,600 ms |
| Fight /t/34 | 73 → 74 | 96 → 94 | 1,170 → 1,090 ms |
| Quiz /t/82 | 76 → 73 | 96 → 97 | 910 → 1,100 ms |

The before and after scores are within run-to-run noise (±3). The remaining cost is Discourse's own JavaScript, which is about 1.6 s of script boot time on a throttled mobile CPU. The theme changes removed about 29 KB of JS from every page, but that is too small to show up in the scores. Disabling unused plugins (chat) is the real lever. SEO is 69 only because of the deliberate noindex. Accessibility is 94–97; links in body text are now underlined.
