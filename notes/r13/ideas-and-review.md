# Round 13 (1 Nov 2026, 09:10–12:30 UK): ideas from Marketing Research's plan, with a strict review

Backup first: ali-archive-2026-11-01-091134-v2026-10-0-latest-1-20261020161054.tar.gz
SHA-256 a326efc51646957847b20e41594f97c57bc365498b324da06d531ed132782ce1 (server = box copy)

The reviewer checks four things: **U**sability, **L**egality (copyright, name/likeness, trademarks), **S**peed, **A**ccuracy (sourced, nothing invented).

| # | Idea (source: plan) | Review | Verdict |
|---|---|---|---|
| 1 | **Opponents A–Z hub**: every one of the 50 opponents with each fight's date, result and method, linking to the fight topic where one exists ("Ali vs each opponent hub") | U: a strong navigation and SEO page, which /t/22 (chronological) doesn't give. L: facts only. S: plain text in a post, no JS. A: generated straight from ali-fight-record.csv (Wikipedia), so no hand-typing | **PASS** |
| 2 | **Ali around the world**: the 16 fights outside the US, by country (the plan's "Ali in the UK", widened to every country so it isn't thin) | U: good for UK and other overseas fans, and covers Cooper, London and Dunn. L: facts only. S: text. A: from the CSV; the summary counts are computed, not typed. Narrowed: no claims about trips or visits beyond the fights, because nothing is sourced | **PASS** |
| 3 | **"Cassius Clay to Muhammad Ali" explainer** | U: a common search question. L: short quotes (fair dealing, attributed), with no photo, to avoid likeness concerns. A: every sentence maps to Wikipedia's Muhammad Ali article (the NOI/name section), plus the CSV for the first fight under each name. Sensitive (religion/race), so it uses neutral wording and quotes his own words rather than our gloss. Reviewer change: drop the Malcolm X falling-out detail (true per Wikipedia, but it isn't needed and invites flame wars) | **PASS with edits** |
| 4 | **85th-birthday launch thread (17 Jan 2027)**, as a draft file only | Fine as a repo draft. Posting is launch work, so it is **not posted**. 85th = 1942+85 = 2027, correct | **PASS (draft only)** |
| 5 | **Trademark audit** (no "Float like a butterfly…", "The Greatest of All Time", "Thrilla in Manila" used as branding) | Read-only audit of the site name, description, logo text, categories and theme strings | **PASS (audit)** |
| 6 | Monthly quiz league / leaderboard | Needs a plugin or server-side scores, and answers are in the client, so it can be gamed. Too heavy for this round | FAIL (later) |
| 7 | "Fight of the month" re-watch thread with footage links | Legal risk: hard to be sure footage is licensed, and YouTube uploads are often unlicensed | FAIL |
| 8 | Contact the Ali Center / post in forums | Messaging and launch work, both banned in this round | FAIL |
| 9 | Disclaimer footer on posts adds "or the Ali family" (to match legal/07) | Accuracy and legal: a good match. But it means editing ~90 posts. Reviewer: one site-wide theme footer line is cheaper and safer than bulk post edits; decided below | see section 2 |

## Final outcomes (round 13, 1 Nov 2026)

| # | Item | Verdict | Built and checked |
|---|------|---------|-------------------|
| 1 | Clay to Ali explainer | PASS (sourced to Wikipedia) | /t/106 live. Owner AliArchive, footer present |
| 2 | Opponents A–Z hub | PASS | /t/107 live, hero button "Opponents A–Z" added. Mac Foster left unlinked (/t/93 is Bob Foster) |
| 3 | Ali around the world | PASS | /t/108 live: 15 fights outside the US, 11 countries. Puerto Rico counted as US territory |
| 4 | On This Day drafts (17 Jan, 25 Feb, 8 Mar, 3 Jun, 1 Oct, 30 Oct) | PASS | /t/109–114 UNLISTED (visible=false, not in latest, not in sitemap). 3 Jun kept minimal. Staff publish by hand |
| 5 | Brand lint | PASS | tools/brand_lint.py: 0 branding hits. The seeded "Float like a butterfly" is caught (exit 1). Fight names in data files and thread links are reported as info only |
| 6 | Trademark fixes | PASS | Hero H1 changed from "The Greatest of All Time" to "61 fights. One fan archive."; quiz top rank changed from "The Greatest!" to "Undisputed champion!". Deployed |
| 7 | Record completeness | PASS | tools/check_record.py: 61 fights, 56-5, CSV matches the explorer. A seeded wrong name is caught |
| 8 | Link and sitemap check | PASS | tools/link_sitemap_check.py: sitemap 105 = public 105. The seeded 404 is caught. 6 external links return 403 to bots (check by hand). ICO link and aliarchive.org fail from the box. Not scheduled |
| 9 | Disclaimer footer and OG | PASS | Site-wide theme footer naming MAE, ABG and the Ali family or estate. site_description (homepage OG and meta) now says unofficial and not affiliated. Per-topic OG uses post excerpts, so it can't be set from the theme |
| 10 | Quiz league | DEFER | Proposal only: notes/r13/quiz-league-proposal.md |
| 11 | Fight-of-the-month footage, outreach | FAIL | Footage rights, and outreach means sending messages (not allowed) |
