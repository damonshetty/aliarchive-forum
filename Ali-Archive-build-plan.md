# Ali Archive build plan
Status as of 24 Oct 2026. Live version: https://cursor.com/canvas/store-1c4c246d-8833-4503-8240-74a030dc65ab/6c1d6f0b-619c-4309-be71-1907fee335f1

Setup: Discourse self-hosted on Hetzner (cx23, Nuremberg, IP <server-ipv4>), domain aliarchive.org at 123 Reg, private repo github.com/damonshetty/aliarchive-forum. Secrets in Documents\Ali-Archive.

## 1. Foundations
- [x] Domain registered (aliarchive.org)
- [x] Local test forum with 8 categories + Legal
- [x] Legal drafts (ToS, privacy, cookies, guidelines, copyright takedown, Online Safety Act risk assessment, disclaimer)
- [x] Private GitHub repo
- [x] Hetzner account
- [x] Hetzner server created and hardened
- [ ] Preview address on the server (in progress)

## 2. Go live hidden
- [ ] Choose aliarchive.org or forum.aliarchive.org
- [ ] DNS A record at 123 Reg -> <server-ipv4>
- [ ] HTTPS
- [ ] Email sending (Brevo/Mailgun) with SPF, DKIM, DMARC
- [ ] legal@ and noreply@ mailboxes
- [ ] One-click sign-in with Google and Apple (privacy policy line added)
- [ ] Dedicated email and password sign-up (works once email sending is set up)
- [ ] Restore forum content on server
- [ ] Keep noindex
- [ ] Off-server backups to PC + tested restore
- [ ] Cloudflare in front

## 3. Design & content
- [ ] Ali-themed design and unofficial logo
- [ ] Header menu
- [ ] Full 61-fight pro record, one thread per fight
- [ ] Timeline, sourced quotes library
- [ ] Hub pages by era / opponent
- [ ] Cassius Clay aliases and misspellings in search

## 4. Lock down & review
- [ ] Privacy of user directory, profiles, JSON endpoints
- [ ] Trust levels and moderation
- [ ] Fill legal placeholders (operator name, address)
- [ ] Solicitor review
- [ ] Independent review (Fishing Site Reviewer bot)

## 5. Launch & SEO
- [ ] Canonicals, noindex thin pages, clean sitemap
- [ ] Titles under 60 characters
- [ ] Structured data validated
- [ ] Google Search Console (DNS TXT at 123 Reg), Bing + IndexNow
- [ ] Backlinks from boxing communities (expect 2-4 months to index)

## 6. Later
- [ ] ICO registration (~GBP 52/yr)
- [ ] Analytics with consent banner
- [ ] Monetisation, careful with Ali trademarks

## Costs (estimates)
| Item | Cost |
|---|---|
| Hetzner server | ~EUR 6.60/mo incl VAT + ~EUR 0.50 IPv4 |
| Email sending | free tier |
| Domain (123 Reg) | existing |
| ICO (later) | ~GBP 52/yr |

## Key rules
- Licensed or public-domain images only
- Cite sources for fights and quotes
- No secrets in git
- Damon approves before anything goes public
