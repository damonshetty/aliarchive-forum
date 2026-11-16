# Pre-launch topic audit (14 Nov 2026)

Read-only check of the preview site [https://<server-ip-dashed>.sslip.io](https://<server-ip-dashed>.sslip.io), gathered on Saturday 14 Nov 2026 (Europe/London). **No live changes were made.**

Companion spreadsheet: [prelaunch-topic-audit-2026-11-14.csv](prelaunch-topic-audit-2026-11-14.csv).

This is a checklist for a staged launch: open the strongest 40–60 topics to Google first, improve thin or templated pages before they are indexed, and keep low-value or duplicate URL types hidden from crawlers.

## Summary

| Rating | Set | Count | What it means |
| --- | --- | --- | --- |
| Index-at-launch | editorial-core | **54** | Strongest public topics to open first (inside the 40–60 target). |
| Index-at-launch | legal-trust | **7** | Terms, privacy and the other legal pages. Index when the site opens; not part of the editorial 40–60. |
| Improve-first | improve-first | **31** | Worth indexing later, but not as they stand (thin templates or JavaScript-only pages). |
| Keep-noindex | keep-noindex | **19** | Should stay hidden: category “About” stubs, a duplicate welcome, and six unlisted 2027 drafts. |
| **Total topics found** | | **111** | 105 listed in the sitemap, plus 6 unlisted “On This Day” drafts. Topics 2, 4 and 6 return 404. |

All 111 first posts are owned by the staff account AliArchive. Every public topic currently has **0 replies**. The site-wide `X-Robots-Tag: noindex, nofollow` header is still on ordinary topic pages, and `robots.txt` still disallows all user-agents except Googlebot (which is allowed so that it can see the noindex header).

## How the figures were gathered

- Public `GET` requests only, throttled (about 0.55s between topic calls), with a normal Chrome user agent that does **not** contain `bot`. A user agent with `bot` in it would have been served Discourse’s crawler HTML, which omits the JavaScript games and quizzes.
- Topic lists: `/latest.json` (86 topics across 3 pages) and `/sitemap_1.xml` (105 topic URLs). `/sitemap_recent.xml` was empty. `/sitemap.xml` is a sitemap index pointing at those two files.
- One `/t/<id>.json` per sitemap id, plus probes of the gaps 2, 4, 6 and 109–120. 109–114 exist and are not visible in lists or the sitemap (`visible: false`, `visibility_reason_id: 3`). 115–120 and 2, 4, 6 are 404.
- Anonymous topic JSON does not include `raw` or a post-level `word_count`. **First-post words** are a count of visible words in the first post’s `cooked` HTML, after tags and lightbox file-name metadata were stripped. **Words after boilerplate** subtracts the repeated graphic caption, the “Over to you” prompt, “Explore more” / “Back to” link rows, and the unofficial-forum footer, so a templated fight thread is not credited for stock phrases.
- **Sources** is “yes” if the first post has a Source(s) line, or a citation to Wikipedia, BoxRec, a news article, an official record, or Wikimedia Commons. Photo credits count. A Creative Commons licence URL alone does not.
- Canonical tags and `X-Robots-Tag` were read from a sample of HTML page types (home, topics, print, raw, lists, search, user directory, tags). See [Canonical tags and duplicates](#canonical-tags-and-duplicates) and [URL types to hide from crawlers](#url-types-to-hide-from-crawlers).

Ratings are editorial judgements against that evidence, not a score from a formula.

## Recommended launch set (54 editorial topics)

This is the 40–60 set. It is hubs, reference pages, sourced stories, later fight threads that already have a unique write-up, the entourage biographies, and the photo galleries.

By category: Fight Record & Stats 23, Entourage & Inner Circle 13, Stories & Memories 5, Photo Archive 4, Debates & Polls 3, Quotes 2, On This Day 1, Commentary & Analysis 1, General 1, Site Feedback 1.

| ID | Title | Category | First-post words | Words after boilerplate | Sources | Replies | Unlisted | Rating | Reason |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 22 | [Complete Professional Record (61 fights)](https://<server-ip-dashed>.sslip.io/t/22) | Fight Record & Stats | 1703 | 1677 | yes | 0 | no | Index-at-launch | Complete 61-fight record table with a source line; core reference page. |
| 40 | [The Big Fights: Ali's most famous bouts](https://<server-ip-dashed>.sslip.io/t/40) | Fight Record & Stats | 510 | 484 | yes | 0 | no | Index-at-launch | Flagship fights hub with substantial unique copy linking out to the bout threads. |
| 41 | [Did Ali really say that? Misattributed Muhammad Ali quotes](https://<server-ip-dashed>.sslip.io/t/41) | Quotes | 487 | 465 | yes | 0 | no | Index-at-launch | Researched misattribution guide with named sources in the copy. |
| 42 | [Famous Muhammad Ali Quotes](https://<server-ip-dashed>.sslip.io/t/42) | Quotes | 551 | 535 | yes | 0 | no | Index-at-launch | Sourced quotes collection with a status key and unique commentary. |
| 44 | [Photo Archive: rules and credits](https://<server-ip-dashed>.sslip.io/t/44) | Photo Archive | 585 | 518 | no | 0 | no | Index-at-launch | Photo rules and credits policy; needed as a public reference at launch. |
| 45 | [Photo Archive: Cassius Clay and the 1960s](https://<server-ip-dashed>.sslip.io/t/45) | Photo Archive | 294 | 278 | yes | 0 | no | Index-at-launch | Photo gallery with public-domain/CC images and credits; substantial unique page. |
| 46 | [Photo Archive: the 1970s](https://<server-ip-dashed>.sslip.io/t/46) | Photo Archive | 1006 | 990 | yes | 0 | no | Index-at-launch | Photo gallery with public-domain/CC images and credits; substantial unique page. |
| 47 | [Photo Archive: later life, honours and memorabilia (1980s onwards)](https://<server-ip-dashed>.sslip.io/t/47) | Photo Archive | 1148 | 1132 | yes | 0 | no | Index-at-launch | Photo gallery with public-domain/CC images and credits; substantial unique page. |
| 51 | [Angelo Dundee: Ali's Trainer and Cornerman](https://<server-ip-dashed>.sslip.io/t/51) | Entourage & Inner Circle | 206 | 190 | yes | 0 | no | Index-at-launch | Distinct biography with cited sources; short but unique, not a stats template. |
| 52 | [Drew 'Bundini' Brown: Cornerman and Hype Man](https://<server-ip-dashed>.sslip.io/t/52) | Entourage & Inner Circle | 198 | 172 | yes | 0 | no | Index-at-launch | Distinct biography with cited sources; short but unique, not a stats template. |
| 53 | [Dr Ferdie Pacheco: 'The Fight Doctor'](https://<server-ip-dashed>.sslip.io/t/53) | Entourage & Inner Circle | 171 | 145 | yes | 0 | no | Index-at-launch | Distinct biography with cited sources; short but unique, not a stats template. |
| 54 | [Gene Kilroy: 'The Facilitator'](https://<server-ip-dashed>.sslip.io/t/54) | Entourage & Inner Circle | 221 | 195 | yes | 0 | no | Index-at-launch | Distinct biography with cited sources; short but unique, not a stats template. |
| 55 | [Howard Bingham: Ali's Photographer and Best Friend](https://<server-ip-dashed>.sslip.io/t/55) | Entourage & Inner Circle | 200 | 184 | yes | 0 | no | Index-at-launch | Distinct biography with cited sources; short but unique, not a stats template. |
| 56 | [Rahaman Ali: The Brother on the Undercard](https://<server-ip-dashed>.sslip.io/t/56) | Entourage & Inner Circle | 163 | 137 | yes | 0 | no | Index-at-launch | Distinct biography with cited sources; short but unique, not a stats template. |
| 57 | [Herbert Muhammad: Ali's Manager](https://<server-ip-dashed>.sslip.io/t/57) | Entourage & Inner Circle | 190 | 164 | yes | 0 | no | Index-at-launch | Distinct biography with cited sources; short but unique, not a stats template. |
| 58 | [Wali 'Blood' Muhammad: The Quiet Man in the Corner](https://<server-ip-dashed>.sslip.io/t/58) | Entourage & Inner Circle | 214 | 188 | yes | 0 | no | Index-at-launch | Distinct biography with cited sources; short but unique, not a stats template. |
| 59 | [Luis Sarria: The Masseur Who Kept Ali Fit](https://<server-ip-dashed>.sslip.io/t/59) | Entourage & Inner Circle | 159 | 133 | yes | 0 | no | Index-at-launch | Distinct biography with cited sources; short but unique, not a stats template. |
| 60 | [Lloyd Wells: Scout, Adviser and 'Main Man'](https://<server-ip-dashed>.sslip.io/t/60) | Entourage & Inner Circle | 168 | 142 | yes | 0 | no | Index-at-launch | Distinct biography with cited sources; short but unique, not a stats template. |
| 61 | [Pat Patterson: Ali's Chief of Security](https://<server-ip-dashed>.sslip.io/t/61) | Entourage & Inner Circle | 182 | 156 | yes | 0 | no | Index-at-launch | Distinct biography with cited sources; short but unique, not a stats template. |
| 62 | [Joe Martin: The Policeman Who Taught Clay to Box](https://<server-ip-dashed>.sslip.io/t/62) | Entourage & Inner Circle | 187 | 161 | yes | 0 | no | Index-at-launch | Distinct biography with cited sources; short but unique, not a stats template. |
| 63 | [Ali's Entourage: The Inner Circle](https://<server-ip-dashed>.sslip.io/t/63) | Entourage & Inner Circle | 383 | 357 | no | 0 | no | Index-at-launch | Entourage hub that introduces the inner-circle biographies. |
| 64 | [Rome 1960: Cassius Clay's Olympic Gold (Light Heavyweight)](https://<server-ip-dashed>.sslip.io/t/64) | Stories & Memories | 323 | 297 | yes | 0 | no | Index-at-launch | Olympic-gold story with unique prose and sources. |
| 65 | [The Exile: the draft, the stripped title and Clay v. US](https://<server-ip-dashed>.sslip.io/t/65) | Stories & Memories | 507 | 481 | yes | 0 | no | Index-at-launch | Substantial sourced write-up of the exile and Clay v. United States. |
| 66 | [On This Day: Muhammad Ali Calendar of Key Dates](https://<server-ip-dashed>.sslip.io/t/66) | On This Day | 447 | 421 | yes | 0 | no | Index-at-launch | Calendar of key dates with unique copy and sources; the live On This Day hub. |
| 67 | [Ali in Numbers: the career by the stats](https://<server-ip-dashed>.sslip.io/t/67) | Fight Record & Stats | 266 | 240 | yes | 0 | no | Index-at-launch | Career stats write-up with sources; unique reference page. |
| 69 | [Rivals: Frazier, Norton and every man Ali fought twice](https://<server-ip-dashed>.sslip.io/t/69) | Commentary & Analysis | 313 | 287 | no | 0 | no | Index-at-launch | Rivals/rematch overview with unique prose; strong supporting hub. |
| 70 | [Poll: what was Ali's greatest win?](https://<server-ip-dashed>.sslip.io/t/70) | Debates & Polls | 154 | 128 | no | 0 | no | Index-at-launch | Unique ‘greatest win’ poll with a short original intro; fine as a supporting page. |
| 71 | [Boxing glossary for Ali fans: KO, RTD, rope-a-dope and more](https://<server-ip-dashed>.sslip.io/t/71) | Fight Record & Stats | 361 | 335 | no | 0 | no | Index-at-launch | Glossary of boxing terms used on the site; unique reference copy. |
| 72 | [Start here: welcome to Ali Archive](https://<server-ip-dashed>.sslip.io/t/72) | General | 210 | 138 | no | 0 | no | Index-at-launch | Main start-here guide; unique tour of the archive and a natural landing page. |
| 73 | [Clay vs Doug Jones (1963): the close call at the Garden](https://<server-ip-dashed>.sslip.io/t/73) | Fight Record & Stats | 195 | 151 | yes | 0 | no | Index-at-launch | Fight thread with a unique story write-up (or equivalent) plus sources, not only a stats block. |
| 74 | [Ali vs George Chuvalo I (1966): 15 rounds in Toronto](https://<server-ip-dashed>.sslip.io/t/74) | Fight Record & Stats | 218 | 174 | yes | 0 | no | Index-at-launch | Fight thread with a unique story write-up (or equivalent) plus sources, not only a stats block. |
| 75 | [Ali vs Zora Folley (1967): the last fight before exile](https://<server-ip-dashed>.sslip.io/t/75) | Fight Record & Stats | 189 | 145 | yes | 0 | no | Index-at-launch | Fight thread with a unique story write-up (or equivalent) plus sources, not only a stats block. |
| 76 | [Ali vs Bugner (1973, 1975): Las Vegas and Kuala Lumpur](https://<server-ip-dashed>.sslip.io/t/76) | Fight Record & Stats | 282 | 230 | yes | 0 | no | Index-at-launch | Fight thread with a unique story write-up (or equivalent) plus sources, not only a stats block. |
| 77 | [Ali vs Wepner (1975): widely credited with inspiring Rocky](https://<server-ip-dashed>.sslip.io/t/77) | Fight Record & Stats | 216 | 172 | yes | 0 | no | Index-at-launch | Fight thread with a unique story write-up (or equivalent) plus sources, not only a stats block. |
| 78 | [Ali vs Ron Lyle (1975): behind on the cards, then round 11](https://<server-ip-dashed>.sslip.io/t/78) | Fight Record & Stats | 199 | 155 | yes | 0 | no | Index-at-launch | Fight thread with a unique story write-up (or equivalent) plus sources, not only a stats block. |
| 79 | [Ali vs Shavers (1977): survival and a last-round rally](https://<server-ip-dashed>.sslip.io/t/79) | Fight Record & Stats | 220 | 176 | yes | 0 | no | Index-at-launch | Fight thread with a unique story write-up (or equivalent) plus sources, not only a stats block. |
| 80 | [Ali Archive badges: how to earn them](https://<server-ip-dashed>.sslip.io/t/80) | Site Feedback | 178 | 152 | no | 0 | no | Index-at-launch | Explains the site’s manual badges; unique supporting page. |
| 81 | [Quiz: how well do you know Ali's record? (10 questions)](https://<server-ip-dashed>.sslip.io/t/81) | Debates & Polls | 300 | 274 | yes | 0 | no | Index-at-launch | Quiz whose questions and answers are in the HTML, so the page is crawlable. |
| 87 | [Quizzes: test your Ali knowledge (10, 20 and 30 questions)](https://<server-ip-dashed>.sslip.io/t/87) | Debates & Polls | 148 | 122 | no | 0 | no | Index-at-launch | Quizzes hub with unique intro and a table of the quiz set. |
| 88 | [Ali vs Brian London (1966): three rounds at Earls Court](https://<server-ip-dashed>.sslip.io/t/88) | Fight Record & Stats | 199 | 152 | yes | 0 | no | Index-at-launch | Fight thread with a unique story write-up (or equivalent) plus sources, not only a stats block. |
| 89 | [Ali vs Mildenberger (1966): the first southpaw challenger](https://<server-ip-dashed>.sslip.io/t/89) | Fight Record & Stats | 191 | 144 | yes | 0 | no | Index-at-launch | Fight thread with a unique story write-up (or equivalent) plus sources, not only a stats block. |
| 90 | [Ali vs Ellis (1971): when Dundee worked the other corner](https://<server-ip-dashed>.sslip.io/t/90) | Fight Record & Stats | 196 | 149 | yes | 0 | no | Index-at-launch | Fight thread with a unique story write-up (or equivalent) plus sources, not only a stats block. |
| 91 | [Ali vs Buster Mathis (1971): the points win in Houston](https://<server-ip-dashed>.sslip.io/t/91) | Fight Record & Stats | 159 | 112 | yes | 0 | no | Index-at-launch | Fight thread with a unique story write-up (or equivalent) plus sources, not only a stats block. |
| 92 | [Ali vs Floyd Patterson II (1972): Patterson's last fight](https://<server-ip-dashed>.sslip.io/t/92) | Fight Record & Stats | 215 | 168 | yes | 0 | no | Index-at-launch | Fight thread with a unique story write-up (or equivalent) plus sources, not only a stats block. |
| 93 | [Ali vs Foster (1972): light-heavyweight champion steps up](https://<server-ip-dashed>.sslip.io/t/93) | Fight Record & Stats | 200 | 153 | yes | 0 | no | Index-at-launch | Fight thread with a unique story write-up (or equivalent) plus sources, not only a stats block. |
| 94 | [Ali vs Coopman (1976): the title fight in Puerto Rico](https://<server-ip-dashed>.sslip.io/t/94) | Fight Record & Stats | 205 | 158 | yes | 0 | no | Index-at-launch | Fight thread with a unique story write-up (or equivalent) plus sources, not only a stats block. |
| 95 | [Ali vs Jimmy Young (1976): the decision the crowd booed](https://<server-ip-dashed>.sslip.io/t/95) | Fight Record & Stats | 182 | 135 | yes | 0 | no | Index-at-launch | Fight thread with a unique story write-up (or equivalent) plus sources, not only a stats block. |
| 96 | [Ali vs Richard Dunn (1976): Ali's last stoppage win](https://<server-ip-dashed>.sslip.io/t/96) | Fight Record & Stats | 198 | 151 | yes | 0 | no | Index-at-launch | Fight thread with a unique story write-up (or equivalent) plus sources, not only a stats block. |
| 97 | [Ali vs Alfredo Evangelista (1977): 15 hard rounds](https://<server-ip-dashed>.sslip.io/t/97) | Fight Record & Stats | 190 | 143 | yes | 0 | no | Index-at-launch | Fight thread with a unique story write-up (or equivalent) plus sources, not only a stats block. |
| 98 | [Muhammad Ali outside the ring: a life timeline, 1942–2016](https://<server-ip-dashed>.sslip.io/t/98) | Stories & Memories | 517 | 483 | yes | 0 | no | Index-at-launch | Life timeline 1942–2016 with unique sourced entries. |
| 105 | [Weigh-In Stories: Ali at the scales (sourced trivia)](https://<server-ip-dashed>.sslip.io/t/105) | Stories & Memories | 413 | 387 | yes | 0 | no | Index-at-launch | Sourced weigh-in stories; unique prose, not a JavaScript game. |
| 106 | [Cassius Clay to Muhammad Ali: how and when the name changed](https://<server-ip-dashed>.sslip.io/t/106) | Stories & Memories | 287 | 271 | yes | 0 | no | Index-at-launch | Sourced explainer of the name change; unique article-length page. |
| 107 | [Ali's opponents A–Z: all 50 men he fought as a pro](https://<server-ip-dashed>.sslip.io/t/107) | Fight Record & Stats | 694 | 678 | yes | 0 | no | Index-at-launch | A–Z of all 50 opponents with a source line and links to fight threads. |
| 108 | [Ali around the world: his 15 fights outside the US](https://<server-ip-dashed>.sslip.io/t/108) | Fight Record & Stats | 434 | 418 | yes | 0 | no | Index-at-launch | Sourced overview of the 15 fights outside the United States. |

### Legal pages (index for trust, not in the 54)

| ID | Title | Category | First-post words | Words after boilerplate | Sources | Replies | Unlisted | Rating | Reason |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 15 | [Terms of Service](https://<server-ip-dashed>.sslip.io/t/15) | Legal | 635 | 583 | no | 0 | no | Index-at-launch | Legal/trust page: index when the site opens, but it is not part of the 40–60 editorial set. |
| 16 | [Privacy Policy](https://<server-ip-dashed>.sslip.io/t/16) | Legal | 501 | 501 | no | 0 | no | Index-at-launch | Legal/trust page: index when the site opens, but it is not part of the 40–60 editorial set. |
| 17 | [Cookie Notice](https://<server-ip-dashed>.sslip.io/t/17) | Legal | 148 | 148 | no | 0 | no | Index-at-launch | Legal/trust page: index when the site opens, but it is not part of the 40–60 editorial set. |
| 18 | [Community Guidelines](https://<server-ip-dashed>.sslip.io/t/18) | Legal | 255 | 255 | no | 0 | no | Index-at-launch | Legal/trust page: index when the site opens, but it is not part of the 40–60 editorial set. |
| 19 | [Copyright & Takedown Policy](https://<server-ip-dashed>.sslip.io/t/19) | Legal | 292 | 292 | no | 0 | no | Index-at-launch | Legal/trust page: index when the site opens, but it is not part of the 40–60 editorial set. |
| 20 | [Online Safety: Risk Assessment and Reporting & Complaints](https://<server-ip-dashed>.sslip.io/t/20) | Legal | 788 | 788 | no | 0 | no | Index-at-launch | Legal/trust page: index when the site opens, but it is not part of the 40–60 editorial set. |
| 21 | [Disclaimer](https://<server-ip-dashed>.sslip.io/t/21) | Legal | 126 | 82 | no | 0 | no | Index-at-launch | Legal/trust page: index when the site opens, but it is not part of the 40–60 editorial set. |

Do not wait for these to “grow”. They should be crawlable once `allow_index_in_robots_txt` is turned on, after the domain cut-over and a working `legal@aliarchive.org` contact.

## Improve-first (31)

### 19 templated fight threads (highest priority)

These share the same layout: a title graphic, a Date / Venue / Result / Record list, an “Over to you” prompt, Wikipedia sources, and navigation links. After boilerplate is removed, most have only about 50–120 words left, and much of that is the stats list itself. There is no “The story” (or equivalent) write-up.

This includes the flagship nights, which people are most likely to search for. They should be improved before they are opened to Google:

- [/t/34 Rumble in the Jungle: Ali vs George Foreman (1974)](https://<server-ip-dashed>.sslip.io/t/34) — 147 first-post words, 81 after boilerplate.
- [/t/35 Thrilla in Manila: Ali vs Frazier III (1975)](https://<server-ip-dashed>.sslip.io/t/35) — 163 / 91.
- [/t/31 Fight of the Century: Ali vs Joe Frazier I (1971)](https://<server-ip-dashed>.sslip.io/t/31) — 149 / 67.
- [/t/25 Clay vs Sonny Liston I (1964)](https://<server-ip-dashed>.sslip.io/t/25) — 151 / 69.
- [/t/26 Ali vs Liston II – the Phantom Punch (1965)](https://<server-ip-dashed>.sslip.io/t/26) — 157 / 75.

The later fight threads already in the launch set (for example [/t/73](https://<server-ip-dashed>.sslip.io/t/73) onwards) are a usable pattern: a short unique story section above or beside the stats, plus sources.

| ID | Title | Category | First-post words | Words after boilerplate | Sources | Replies | Unlisted | Rating | Reason |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 23 | [Clay vs Archie Moore (1962)](https://<server-ip-dashed>.sslip.io/t/23) | Fight Record & Stats | 141 | 75 | yes | 0 | no | Improve-first | Templated stats block, credit, sources and ‘over to you’ prompt, with little unique write-up. |
| 24 | [Clay vs Henry Cooper I (1963)](https://<server-ip-dashed>.sslip.io/t/24) | Fight Record & Stats | 134 | 52 | yes | 0 | no | Improve-first | Templated stats block, credit, sources and ‘over to you’ prompt, with little unique write-up. |
| 25 | [Clay vs Sonny Liston I (1964)](https://<server-ip-dashed>.sslip.io/t/25) | Fight Record & Stats | 151 | 69 | yes | 0 | no | Improve-first | Templated stats block, credit, sources and ‘over to you’ prompt, with little unique write-up. |
| 26 | [Ali vs Liston II – the Phantom Punch (1965)](https://<server-ip-dashed>.sslip.io/t/26) | Fight Record & Stats | 157 | 75 | yes | 0 | no | Improve-first | Templated stats block, credit, sources and ‘over to you’ prompt, with little unique write-up. |
| 27 | [Ali vs Floyd Patterson I (1965)](https://<server-ip-dashed>.sslip.io/t/27) | Fight Record & Stats | 145 | 63 | yes | 0 | no | Improve-first | Templated stats block, credit, sources and ‘over to you’ prompt, with little unique write-up. |
| 28 | [Ali vs Henry Cooper II (1966)](https://<server-ip-dashed>.sslip.io/t/28) | Fight Record & Stats | 155 | 99 | yes | 0 | no | Improve-first | Templated stats block, credit, sources and ‘over to you’ prompt, with little unique write-up. |
| 29 | [Ali vs Ernie Terrell – "What's my name?" (1967)](https://<server-ip-dashed>.sslip.io/t/29) | Fight Record & Stats | 169 | 113 | yes | 0 | no | Improve-first | Templated stats block, credit, sources and ‘over to you’ prompt, with little unique write-up. |
| 30 | [Ali vs Jerry Quarry I – the comeback (1970)](https://<server-ip-dashed>.sslip.io/t/30) | Fight Record & Stats | 136 | 54 | yes | 0 | no | Improve-first | Templated stats block, credit, sources and ‘over to you’ prompt, with little unique write-up. |
| 31 | [Fight of the Century: Ali vs Joe Frazier I (1971)](https://<server-ip-dashed>.sslip.io/t/31) | Fight Record & Stats | 149 | 67 | yes | 0 | no | Improve-first | Templated stats block, credit, sources and ‘over to you’ prompt, with little unique write-up. |
| 32 | [Ali vs Ken Norton I & II (1973)](https://<server-ip-dashed>.sslip.io/t/32) | Fight Record & Stats | 177 | 95 | yes | 0 | no | Improve-first | Templated stats block, credit, sources and ‘over to you’ prompt, with little unique write-up. |
| 33 | [Ali vs Joe Frazier II (1974)](https://<server-ip-dashed>.sslip.io/t/33) | Fight Record & Stats | 149 | 67 | yes | 0 | no | Improve-first | Templated stats block, credit, sources and ‘over to you’ prompt, with little unique write-up. |
| 34 | [Rumble in the Jungle: Ali vs George Foreman (1974)](https://<server-ip-dashed>.sslip.io/t/34) | Fight Record & Stats | 147 | 81 | yes | 0 | no | Improve-first | Templated stats block, credit, sources and ‘over to you’ prompt, with little unique write-up. |
| 35 | [Thrilla in Manila: Ali vs Frazier III (1975)](https://<server-ip-dashed>.sslip.io/t/35) | Fight Record & Stats | 163 | 91 | yes | 0 | no | Improve-first | Templated stats block, credit, sources and ‘over to you’ prompt, with little unique write-up. |
| 36 | [Ali vs Ken Norton III (1976)](https://<server-ip-dashed>.sslip.io/t/36) | Fight Record & Stats | 144 | 62 | yes | 0 | no | Improve-first | Templated stats block, credit, sources and ‘over to you’ prompt, with little unique write-up. |
| 37 | [Ali vs Leon Spinks I & II (1978)](https://<server-ip-dashed>.sslip.io/t/37) | Fight Record & Stats | 202 | 120 | yes | 0 | no | Improve-first | Templated stats block, credit, sources and ‘over to you’ prompt, with little unique write-up. |
| 38 | [Ali vs Larry Holmes – The Last Hurrah (1980)](https://<server-ip-dashed>.sslip.io/t/38) | Fight Record & Stats | 146 | 80 | yes | 0 | no | Improve-first | Templated stats block, credit, sources and ‘over to you’ prompt, with little unique write-up. |
| 39 | [Drama in Bahama: Ali vs Trevor Berbick (1981)](https://<server-ip-dashed>.sslip.io/t/39) | Fight Record & Stats | 136 | 70 | yes | 0 | no | Improve-first | Templated stats block, credit, sources and ‘over to you’ prompt, with little unique write-up. |
| 48 | [Ali vs Cleveland Williams (1966)](https://<server-ip-dashed>.sslip.io/t/48) | Fight Record & Stats | 140 | 74 | yes | 0 | no | Improve-first | Templated stats block, credit, sources and ‘over to you’ prompt, with little unique write-up. |
| 49 | [Ali vs Oscar Bonavena – the comeback (1970)](https://<server-ip-dashed>.sslip.io/t/49) | Fight Record & Stats | 142 | 76 | yes | 0 | no | Improve-first | Templated stats block, credit, sources and ‘over to you’ prompt, with little unique write-up. |

### JavaScript-heavy pages (12)

Quizzes [/t/81](https://<server-ip-dashed>.sslip.io/t/81) and the quizzes hub [/t/87](https://<server-ip-dashed>.sslip.io/t/87) can go in the first wave because the questions (or a real intro and quiz table) are in the HTML. The others are Improve-first: a crawler, and a browser whose user agent contains `bot`, mainly see a short intro and a “Loading…” placeholder.

| ID | Title | Category | First-post words | Words after boilerplate | Sources | Replies | Unlisted | Rating | Reason |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 68 | [Fight Record Explorer: filter all 61 fights](https://<server-ip-dashed>.sslip.io/t/68) | Fight Record & Stats | 139 | 113 | yes | 0 | no | Improve-first | Useful hub, but the explorer is JavaScript; the crawlable intro is short. Add a static summary before indexing. |
| 82 | [Quiz: Beginner — 10 questions on Muhammad Ali](https://<server-ip-dashed>.sslip.io/t/82) | Debates & Polls | 143 | 117 | yes | 0 | no | Improve-first | Questions run in JavaScript, so crawlers mainly see a short intro shared with the other quizzes. |
| 83 | [Quiz: The Clay Years — 10 questions on 1960–1964](https://<server-ip-dashed>.sslip.io/t/83) | Debates & Polls | 149 | 123 | yes | 0 | no | Improve-first | Questions run in JavaScript, so crawlers mainly see a short intro shared with the other quizzes. |
| 84 | [Quiz: The 1970s — 20 questions on Ali's comeback decade](https://<server-ip-dashed>.sslip.io/t/84) | Debates & Polls | 142 | 116 | yes | 0 | no | Improve-first | Questions run in JavaScript, so crawlers mainly see a short intro shared with the other quizzes. |
| 85 | [Quiz: Rivals & Rematches — 20 questions](https://<server-ip-dashed>.sslip.io/t/85) | Debates & Polls | 142 | 116 | yes | 0 | no | Improve-first | Questions run in JavaScript, so crawlers mainly see a short intro shared with the other quizzes. |
| 86 | [Quiz: Ultimate Expert — 30 questions for the real fans](https://<server-ip-dashed>.sslip.io/t/86) | Debates & Polls | 142 | 116 | yes | 0 | no | Improve-first | Questions run in JavaScript, so crawlers mainly see a short intro shared with the other quizzes. |
| 99 | [Ali Fight of the Day: a daily guess-the-opponent puzzle](https://<server-ip-dashed>.sslip.io/t/99) | Debates & Polls | 120 | 94 | yes | 0 | no | Improve-first | JavaScript puzzle; crawlers see a short intro and a ‘Loading…’ placeholder, not the game. |
| 100 | [Higher or Lower: which Ali fight came first?](https://<server-ip-dashed>.sslip.io/t/100) | Debates & Polls | 101 | 75 | yes | 0 | no | Improve-first | JavaScript puzzle; crawlers see a short intro and a ‘Loading…’ placeholder, not the game. |
| 101 | [Who said it? Real Ali quotes vs misattributed lines](https://<server-ip-dashed>.sslip.io/t/101) | Debates & Polls | 115 | 89 | yes | 0 | no | Improve-first | JavaScript puzzle; crawlers see a short intro and a ‘Loading…’ placeholder, not the game. |
| 102 | [Games: daily Ali puzzle, Higher or Lower and Who said it?](https://<server-ip-dashed>.sslip.io/t/102) | Debates & Polls | 172 | 146 | no | 0 | no | Improve-first | Games hub with a short intro that points at JavaScript puzzles; expand the intro or keep noindex. |
| 103 | [Weigh-In: guess Ali's weight on fight day](https://<server-ip-dashed>.sslip.io/t/103) | Debates & Polls | 157 | 131 | yes | 0 | no | Improve-first | JavaScript puzzle; crawlers see a short intro and a ‘Loading…’ placeholder, not the game. |
| 104 | [Who weighed more? Ali vs his opponents at the weigh-in](https://<server-ip-dashed>.sslip.io/t/104) | Debates & Polls | 139 | 113 | yes | 0 | no | Improve-first | JavaScript puzzle; crawlers see a short intro and a ‘Loading…’ placeholder, not the game. |

## Keep-noindex (19)

| ID | Title | Category | First-post words | Words after boilerplate | Sources | Replies | Unlisted | Rating | Reason |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | [About the Site Feedback category](https://<server-ip-dashed>.sslip.io/t/1) | Site Feedback | 14 | 14 | no | 0 | no | Keep-noindex | Category definition page: short boilerplate, little unique content; hide from crawlers. |
| 3 | [About the General category](https://<server-ip-dashed>.sslip.io/t/3) | General | 16 | 16 | no | 0 | no | Keep-noindex | Category definition page: short boilerplate, little unique content; hide from crawlers. |
| 5 | [Welcome to Ali Archive: start here](https://<server-ip-dashed>.sslip.io/t/5) | General | 140 | 140 | yes | 0 | no | Keep-noindex | Shorter welcome that already points at /t/72; treat as a duplicate (redirect or keep noindex). |
| 7 | [About the Fight Record & Stats category](https://<server-ip-dashed>.sslip.io/t/7) | Fight Record & Stats | 14 | 14 | no | 0 | no | Keep-noindex | Category definition page: short boilerplate, little unique content; hide from crawlers. |
| 8 | [About the Stories & Memories category](https://<server-ip-dashed>.sslip.io/t/8) | Stories & Memories | 9 | 9 | no | 0 | no | Keep-noindex | Category definition page: short boilerplate, little unique content; hide from crawlers. |
| 9 | [About the Commentary & Analysis category](https://<server-ip-dashed>.sslip.io/t/9) | Commentary & Analysis | 13 | 13 | no | 0 | no | Keep-noindex | Category definition page: short boilerplate, little unique content; hide from crawlers. |
| 10 | [About the Quotes category](https://<server-ip-dashed>.sslip.io/t/10) | Quotes | 15 | 15 | no | 0 | no | Keep-noindex | Category definition page: short boilerplate, little unique content; hide from crawlers. |
| 11 | [About the Memorabilia & memories category](https://<server-ip-dashed>.sslip.io/t/11) | Memorabilia & memories | 44 | 44 | no | 0 | no | Keep-noindex | Category definition page: short boilerplate, little unique content; hide from crawlers. |
| 12 | [About the On This Day category](https://<server-ip-dashed>.sslip.io/t/12) | On This Day | 15 | 15 | no | 0 | no | Keep-noindex | Category definition page: short boilerplate, little unique content; hide from crawlers. |
| 13 | [About the Debates & Polls category](https://<server-ip-dashed>.sslip.io/t/13) | Debates & Polls | 14 | 14 | no | 0 | no | Keep-noindex | Category definition page: short boilerplate, little unique content; hide from crawlers. |
| 14 | [About the Legal category](https://<server-ip-dashed>.sslip.io/t/14) | Legal | 6 | 6 | no | 0 | no | Keep-noindex | Category definition page: short boilerplate, little unique content; hide from crawlers. |
| 43 | [About the Photo Archive category](https://<server-ip-dashed>.sslip.io/t/43) | Photo Archive | 87 | 87 | no | 0 | no | Keep-noindex | Category definition page: short boilerplate, little unique content; hide from crawlers. |
| 50 | [About the Entourage & Inner Circle category](https://<server-ip-dashed>.sslip.io/t/50) | Entourage & Inner Circle | 11 | 11 | no | 0 | no | Keep-noindex | Category definition page: short boilerplate, little unique content; hide from crawlers. |
| 109 | [On This Day, 17 January: Muhammad Ali born, Louisville, 1942](https://<server-ip-dashed>.sslip.io/t/109) | On This Day | 98 | 82 | yes | 0 | yes | Keep-noindex | Unlisted staff draft, timed to publish in 2027; keep out of the sitemap until the day it goes live. |
| 110 | [On This Day, 25 February: Clay beats Liston, 1964](https://<server-ip-dashed>.sslip.io/t/110) | On This Day | 107 | 91 | yes | 0 | yes | Keep-noindex | Unlisted staff draft, timed to publish in 2027; keep out of the sitemap until the day it goes live. |
| 111 | [On This Day, 8 March: the Fight of the Century, 1971](https://<server-ip-dashed>.sslip.io/t/111) | On This Day | 99 | 83 | yes | 0 | yes | Keep-noindex | Unlisted staff draft, timed to publish in 2027; keep out of the sitemap until the day it goes live. |
| 112 | [On This Day, 3 June: remembering Muhammad Ali (1942–2016)](https://<server-ip-dashed>.sslip.io/t/112) | On This Day | 92 | 76 | yes | 0 | yes | Keep-noindex | Unlisted staff draft, timed to publish in 2027; keep out of the sitemap until the day it goes live. |
| 113 | [On This Day, 1 October: the Thrilla in Manila, 1975](https://<server-ip-dashed>.sslip.io/t/113) | On This Day | 98 | 82 | yes | 0 | yes | Keep-noindex | Unlisted staff draft, timed to publish in 2027; keep out of the sitemap until the day it goes live. |
| 114 | [On This Day, 30 October: the Rumble in the Jungle, 1974](https://<server-ip-dashed>.sslip.io/t/114) | On This Day | 107 | 91 | yes | 0 | yes | Keep-noindex | Unlisted staff draft, timed to publish in 2027; keep out of the sitemap until the day it goes live. |

[/t/5](https://<server-ip-dashed>.sslip.io/t/5) (“Welcome to Ali Archive: start here”) already sends readers to [/t/72](https://<server-ip-dashed>.sslip.io/t/72). Prefer a redirect to /t/72, or leave /t/5 out of the sitemap.

The six unlisted “On This Day” posts are correctly absent from the sitemap today. When each one is published, rate it again; they are short (about 120–130 topic words) and will need a little unique body text if they are to be indexed as more than a date stub.

## Category and tag pages

A category URL should stay noindex until it holds about three solid topics (not counting the “About” stub). Snapshot of public topic counts, excluding “About” pages and the six unlisted drafts:

| Category | Public topics (ex-About) | In the 54? | Category URL at launch |
| --- | ---: | --- | --- |
| Fight Record & Stats | 42 | Most of the hubs, the later fight write-ups, and the record table | Index (the category has far more than three strong topics). Keep the early templated fight URLs noindex until improved. |
| Entourage & Inner Circle | 13 | All 12 bios plus the hub | Index. |
| Debates & Polls | 14 | Poll, one HTML quiz, quizzes hub | Index the category only if the JavaScript quizzes and games are kept noindex, so the category is not a list of thin URLs. |
| Photo Archive | 4 | All four | Index. |
| Stories & Memories | 5 | All five | Index. |
| Legal | 7 | Legal-trust set | Index. |
| Quotes | 2 | Both | Keep the category noindex until a third solid topic exists. |
| General | 2 (one is the /t/5 duplicate) | /t/72 only | Keep noindex. |
| Commentary & Analysis | 1 | /t/69 | Keep noindex. |
| On This Day | 1 live (+ 6 unlisted drafts) | /t/66 | Keep noindex until more dated posts are live. |
| Memorabilia & memories | 0 | — | Keep noindex. The category is empty. |
| Site Feedback | 1 (/t/80 badges) | /t/80 only | Keep the category noindex (only one solid topic). |

No public tags were returned by `/tags.json` (staff-only tags are not visible when logged out). `/tags` should stay noindex in any case.

## URL types to hide from crawlers

Hide these at launch (robots.txt and/or a noindex header or meta tag), including after `allow_index_in_robots_txt` is turned on:

| URL type | Example | Why |
| --- | --- | --- |
| Preview host | `https://<server-ip-dashed>.sslip.io/…` | Must 301 to `https://aliarchive.org/…` before indexing is allowed, so Google never treats the preview host as a second copy of the site. |
| User directory and profiles | `/u/`, `/u/<username>` | Thin, private-leaning pages; not archive content. |
| Search | `/search`, `/search?q=` | Infinite query URLs. `/search?q=ali` already canonicalises to `/search`, which is good, but the URL should still be noindex. |
| Faceted / sorted lists | `/latest?order=views`, `/c/…?order=views` | Filtered duplicates of the same list. These two samples already canonicalise to the clean list URL. |
| Paginated lists | `/latest?page=2` | **Canonical currently points at itself**, so this is a real duplicate risk once noindex is lifted. |
| List hubs | `/latest`, `/top`, `/categories` | Navigation, not unique documents. |
| Tag lists and tag pages | `/tags`, `/tag/…` | Empty today; keep hidden if tags are added, until a tag has several solid topics. |
| Print views | `/t/<slug>/<id>/print` | Full copy of the topic. **Canonical currently points at the print URL itself.** |
| Raw and JSON | `/raw/<id>`, `/t/<id>.json` | Alternative representations. No canonical tag (raw is `text/plain`). |
| Short topic IDs | `/t/40` | Already 301s (and canonicalises) to the slug URL. No extra work. |
| The old /t/40 slug | `/t/muhammad-alis-famous-fights/40` | Already 301s to `/t/the-big-fights-alis-most-famous-bouts/40`. |

Discourse’s default `robots.txt` rules should be reviewed on the day indexing is switched on, then tightened for `/print`, `/raw`, `/u/`, `/search`, `/tags`, and list query-strings if those are not already covered.

Thin categories (see the table above) and Improve-first / Keep-noindex topics should be kept out of the **sitemap** even if a crawler could request the URL. Today `/sitemap_1.xml` lists all 105 public topics, including the 12 “About” stubs, /t/5, the 19 templated fight threads, and the JavaScript quizzes and games. At launch, cut the sitemap down to the 54 editorial topics plus the 7 legal pages (61 URLs), or to the editorial 54 only if the legal pages are left as ordinary crawlable URLs outside the sitemap.

## Canonical tags and duplicates

Checked on the live preview (host in every canonical is still `https://<server-ip-dashed>.sslip.io`):

| Page | Canonical found | Problem? |
| --- | --- | --- |
| Home `/` | `https://<server-ip-dashed>.sslip.io/` | Host will need to be `aliarchive.org` after cut-over. |
| Topic `/t/the-big-fights-alis-most-famous-bouts/40` | Self (slug URL) | Good, once the host changes. |
| Short `/t/40` | 200/canonical on the slug URL (request ended on the slug) | Good. |
| `/t/…/40?u=aliarchive` | Clean topic URL (query stripped) | Good. |
| `/latest?order=views` | `/latest` | Good. |
| `/c/fight-record-stats/5?order=views` | Clean category URL | Good. |
| `/search?q=ali` | `/search` | Good (still noindex the URL). |
| `/latest?page=2` | `/latest?page=2` (self) | **Yes — paginated list is a duplicate of `/latest`.** |
| `/t/…/40/print` and `/t/…/34/print` | The print URL itself | **Yes — print is a duplicate of the topic.** |
| `/raw/40`, `/t/40.json` | None | Hide with robots/noindex; do not leave them crawlable. |
| `/latest`, `/top`, `/categories`, `/about` | Self | Hide list/about-system pages from the index. |

Topic pages do not set a `<meta name="robots">` tag. While the preview is hidden, they rely on the `X-Robots-Tag: noindex, nofollow` response header.

### `X-Robots-Tag` gap (preview)

Most HTML pages send `X-Robots-Tag: noindex, nofollow`. These did **not**, when requested with a normal browser user agent on 14 Nov 2026:

- `/u/` and `/u` (user directory)
- `/tags`
- a 404 URL

`robots.txt` allows Googlebot to fetch `/` (and only blocks `/uploads/*` for Googlebot). So Googlebot could retrieve the user directory and the tags page on the preview host **without** a noindex header.

**Fixed 15 Nov 2026 (Europe/London).** Discourse’s own `allow_index_in_robots_txt = false` already tags ordinary topic pages, but HTML requests that raise `RenderEmpty` (`check_xhr`) or `Discourse::NotFound` are rescued without that `after_action`, so the header was missing on `/u/` and 404s. `hide_user_profiles_from_public` would have changed public profile behaviour and would not have covered `/tags` or 404s, so it was left off. The fix is a minimal nginx `add_header X-Robots-Tag $aa_x_robots_tag always;` in `location @discourse`, driven by a map on `$status:$uri` for `/u/`, `/users/`, `/tag/`, `/tags/` and any 404. The map default is empty, so topic pages keep only Discourse’s own header and will not stay noindex at launch. Snippets live in `server/nginx/outlets/` and are installed from `server/app.yml.template` so they survive a rebuild. `robots.txt` was not changed (Googlebot can still crawl to see the tag). Verified with full GET requests and a normal browser user agent: `/t/40` (200, page loaded), `/u/AliArchive`, `/u/`, `/tags`, `/tag/does-not-exist-aa-audit` (no public tags, so this is a 404 tag URL) and a generic 404 all send `X-Robots-Tag: noindex, nofollow`.

**Extended 16 Nov 2026 (Europe/London).** The same map now keys on `$status:$uri:$arg_page` and also tags `/t/.../print`, any URL with a `page` query, `/raw/` and `.json` with `noindex, nofollow`, so those stay noindex after `allow_index_in_robots_txt` is turned on. Print views and `/latest?page=2` still canonicalise to themselves; the header is what keeps them out of the index. Verified with full GET requests and a normal browser user agent. The launch-only topic whitelist and trimmed sitemap are prepared in `notes/launch/` but have not been installed, and the site-wide noindex setting has not been changed.

## Checklist

- [ ] **Wait for DNS cut-over:** 301 the preview host (`sslip.io`) to `aliarchive.org` and confirm every canonical uses the real host, before lifting noindex. Exact steps are in `notes/launch/runbook.md`.
- [x] Close the `X-Robots-Tag` gap on `/u/`, `/tags`, `/tag/` and 404 responses (done 15 Nov 2026). Leave this nginx map in place at launch.
- [x] Add noindex for `/t/.../print`, paginated lists (`?page=`), `/raw/` and `.json` (done 16 Nov 2026, same nginx map). Print views and `/latest?page=2` still canonicalise to themselves; the header is what will keep them out of the index at launch. `/search` is still outstanding.
- [ ] Confirm Discourse’s default `robots.txt` once `allow_index_in_robots_txt` is true, and tighten it if needed. Do not block Googlebot in `robots.txt` before it can see noindex tags.
- [ ] **Wait for launch (script ready, do not run yet):** shrink `/sitemap_1.xml` to the staged set with `tools/apply_launch_indexing.sh`, after Damon's review of `notes/launch/indexable-topic-ids.txt`. Method: `notes/launch/sitemap-staging.md`. Then submit that sitemap in Google Search Console after cut-over.
- [ ] Redirect or noindex [/t/5](https://<server-ip-dashed>.sslip.io/t/5) in favour of [/t/72](https://<server-ip-dashed>.sslip.io/t/72).
- [ ] Add a unique story write-up to the 19 templated fight threads, starting with /t/34, /t/35, /t/31, /t/25 and /t/26, then re-rate them.
- [ ] Add crawlable intro text (or static summaries) to the JavaScript explorer, quizzes and games before they are indexed.
- [ ] Keep thin categories and all tag pages noindex until they hold about three solid topics.
- [ ] Re-rate each unlisted “On This Day” post when it is published.
- [ ] Do not open indexing until the items above, plus the existing launch blockers (DNS, Brevo, legal contact, owner details), are done.

## Blocked / limits

- Logged-out topic JSON has no `raw` field, so word counts come from `cooked` HTML.
- Staff-only tags (if any) are invisible in this pass; `/tags.json` returned an empty public list.
- Category “new topic” templates were not inspected (that would need the composer or an admin view).
- Print, raw, search and profile checks are a sample of URL types, not every topic’s print URL.
- The 14 Nov audit itself did not log in, write, or change any Discourse or server setting. The 15 Nov follow-up took a Discourse backup and added the nginx `X-Robots-Tag` snippets described above; `robots.txt` and all other site settings were left as they were.
