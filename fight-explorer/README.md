# Fight explorer: Ali's record, re-sourced field by field

The forum's Fight Record Explorer used to show a 61-fight table copied from Wikipedia. This folder rebuilds that record so
that **every field says where it comes from**. Wikipedia, BoxRec and other aggregators were used only as leads to find
contemporary reports; they are never cited. Nothing is filled in by guessing: a field without a primary source stays
marked **"not yet verified"** and shows the old value as a lead.

## Where verification stands (29 Nov 2026)

**The rule.** A field is **verified** (or **corrected**) only when at least one cited source is *contemporary* (written at the
time, or a primary record) **and was read in full** (the whole article, or the whole newspaper page OCR). A field resting only
on later (retrospective) text, an editorial heading or a search-index excerpt is **partial**, whatever the quote says. Each
source in `data/sources.json` records `kind`, `read` (full text / excerpt / abstract) and `checked` (the date it was read), and
every explorer line shows them, with the quote and a link.

| Fights | Count | Which |
|---|---:|---|
| Verified | 7 | #11, #14, #15, #16, #17, #46, #47: core fields and both weights from contemporary reports read in full |
| Partly verified | 9 | #1, #7, #13, #20, #32, #43, #51, #58, #59 |
| Disputed | 3 | #19 Cooper I stoppage time (single excerpt-only source vs the old record), #21 Liston II knockout time, #60 Holmes method and round (loss and stoppage verified) |
| Not yet verified | 42 | no primary source checked yet; old values shown as leads |

Fields: 104 verified, 7 corrected, 29 partial, 4 disputed, 527 not yet verified (11 fields × 61 fights).
Under the stricter rule these dropped to partial: **#1** (2005 LA Times obituary and an undated AP "Today in Sports History",
both excerpt-only), **#51, #58, #59** (a 1984 NYT retrospective), **#19** (the 2016 page's own heading and a reprint excerpt)
and all of **#21** except its disputed time (NYT 1965 pages read only as excerpts).
All 135 quotes (including the "differs" headlines) were re-checked verbatim against the source text as read (`verify_quotes.py`).

**Stoppages follow the official result as reported at the time.** Where a contemporary headline words it differently, the line
says so. The old record writes corner stoppages as RTD in the last completed round; that is a recording convention for the same
facts, so the line says "official result (old record: …)" rather than calling the old record wrong.
- #20 Liston I: **TKO 7**, "scored as a technical knockout in the seventh round" (NYT 1964; AP the same). Old record RTD 6.
- #60 Holmes: the loss and the stoppage are **verified** (Ali did not come out for the 11th round), but **method and round are
  disputed**, because the contemporary sources write it three ways and the WBC's own record hasn't been seen: the NYT report,
  "unable to answer the bell for the 11th round" (retired after 10 completed rounds); the NYT's forecast of the WBC record,
  "the fight will go into the record book as an 11th-round knockout"; and the Washington Post headline, "Holmes Stops Ali With
  TKO After Round 10" (headline excerpt). Old record RTD 10. #60 is therefore a disputed fight, not a verified one.
- #51 Frazier III stays RTD 14 from the old record and is partial: its only source is the 1984 retrospective.

**Credit.** Values marked "not yet verified", and the nickname and title notes, still come from the older record adapted from
Wikipedia (the "Professional boxing record" table in "Boxing career of Muhammad Ali", revision 1376342853 of 23 Sep 2026,
current when it was read on 24 Oct 2026, [https://en.wikipedia.org/w/index.php?title=Boxing_career_of_Muhammad_Ali&oldid=1376342853#Professional_boxing_record](https://en.wikipedia.org/w/index.php?title=Boxing_career_of_Muhammad_Ali&oldid=1376342853#Professional_boxing_record),
by Wikipedia contributors; that Wikipedia text is licensed under [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/)). The explorer shows that
credit with links under the table, and each such row says "shown from the older Wikipedia-derived record". Values worked out
from a source (dateline + "last night", "a quote names him") show that explanation in the line.

### What the sources changed

| Fight | Field | Old record | Contemporary source says |
|---|---|---|---|
| #11 Banks (1962) | weights | 194 / 191 | **194½ / 191¼** (The New Yorker, Liebling) |
| #16 Moore (1962) | rounds scheduled | 10 | **12** (AP, Oregon Statesman) |
| #16 | Moore's weight | 192 | **197** (AP) |
| #20 Liston I (1964) | method / round | RTD 6 | **TKO 7**, the official result (a convention difference, see above) |
| #20 | venue | Convention Center | **Convention Hall** (NYT) |
| #21 Liston II (1965) | knockout time | 2:12 | **Disputed**: 1:00 official timekeeper's figure vs 1:54 from the TV film (both NYT, 27 May 1965, excerpts); the old record's 2:12 is shown as the old-record reading |
| #21 | venue | Civic Center | Central Maine Youth Center (NYT excerpt; partial) |
| #19 Cooper I (1963) | stoppage time | 2:15 | **Disputed / single source**: 1:15, "sent to his corner after 1min 15sec of the 5th round" (The Times' 1963 report, reprinted 2016, excerpt only) vs the old record's 2:15 |
| #1 Hunsaker (1960) | weights | 192 / 186 | not used: a Courier-Journal text seen only via an aggregator gives them the other way round |

Not changed: #7 Sabedong (1961, "Winchester, Nevada") and #60 Holmes (1980, "Paradise, Nevada"). The contemporary reports
are datelined Las Vegas, but Winchester and Paradise are unincorporated towns in the Las Vegas area (Caesars Palace is in
Paradise), so the old record's names stand. Both are shown as verified with the note "dateline: Las Vegas".

## Architecture

```
content/ali-fight-record.csv ─┐ (old record = leads only)
content/weighins.csv ─────────┤
fight-explorer/data/evidence.json ─┤ per-field citations: source id + short verbatim quote
fight-explorer/data/sources.json ──┘ publisher, date, URL, contemporary or retrospective, how it was read
            │  build.py (deterministic; --check in CI)
            ├─► fight-explorer/data/fights.json   every field: value, status, citations, old value
            └─► theme/assets/explorerdata.js       the existing explorer's asset + status + provenance lines
                       │
                       ├─► aa-explorer.js (forum theme): "Sources" column, status filter, coverage line
                       └─► api/ (optional .NET 8 minimal API): /fights, /fights/{no}, /fights?status=, /sources, /stats
```

Field statuses: **verified** (a contemporary source read in full agrees with the old record), **corrected** (it contradicts
it; the source's value is used and the old one kept visible), **partial** (only later, editorial or excerpt-only sources),
**disputed** (sources disagree; no single value, every reading shown with its source, plus the old record's value marked as
such), **unverified**. A fight is *verified* only when all core fields and both weights are verified or corrected.

## Tech
- Python 3 (build, quote re-check), static JSON (no server needed for the forum)
- .NET 8 minimal API + xUnit (29 tests: data integrity and the API over HTTP)
- Playwright + axe-core harness that runs the real theme explorer code in a browser
- GitHub Actions: `.github/workflows/fight-explorer.yml`

## How it's tested
- `python3 fight-explorer/build.py --check`: outputs match the evidence (CI).
- `python3 tools/check_record.py`: explorer still matches the old record except where a source corrected it; 61 fights, 56-5.
- `dotnet test fight-explorer/AliArchive.Fights.sln`: 61 fights 1–61; 56-5; every checked field cites a known source with a
  short quote; no aggregator is ever cited; verified/corrected fields cite a contemporary full-text source and partial ones
  don't; every source records how it was read and when; #1/#51/#58/#59 are partial and #19's time is disputed; #60's loss is
  verified and its method and round are disputed with all three contemporary readings; no line has a double full stop; the New
  Yorker piece is dated by its 3 March 1962 print issue; the CC BY-SA credit names the table and links the exact Wikipedia revision; disputes carry ≥ 2 readings each
  with its own source (the old-record reading excepted) and no single value;
  corrected fields keep the old value; fight status follows its fields; weights plausible; stats and the explorer asset
  agree with the data; the API filters, 404s and 400s. A seeded Wikipedia source makes the aggregator test fail.
- `node fight-explorer/harness/check.mjs`: 61 rows, the "Not yet verified" badge count matches the data, both disputed times
  show every reading, every citation shows its quote, link, how it was read and the checked-on date, the CC BY-SA credit is
  shown, the status filter works, no horizontal scroll at 320 px, axe WCAG 2.2 AA clean (20/20 checks).
- `python3 fight-explorer/verify_quotes.py --cache <dir>`: every quote found verbatim in the source text as read
  (133/133). The cached texts are not committed (other publishers' copyright); only short quotes are.

## Apply to the live forum (not done; for the owner)
1. Merge, then deploy the theme as usual (`./deploy_theme.sh pre-explorer-sources`): it uploads the new `explorerdata`
   asset and the explorer JS/CSS. No database or post changes.
2. Check the explorer topic: the coverage line, the "Sources" column and a disputed row (#21).
Rollback: re-import the theme export the deploy script saved (`backups/theme/theme2-pre-pre-explorer-sources.zip`).
The API is optional and is not deployed by this PR.

## Open points
- 42 fights have no primary source yet, and 9 are partial. Sources in use: NYT archive pages read in full (big fights), the
  Historic Oregon Newspapers OCR pages (University of Oregon; AP and UPI reports, 1961–63) and The New Yorker. The
  `nytimes.com/…/archives/` pages, apnews.com and thetimes.com block automated reading, so those were read only as excerpts and
  can no longer make a field verified. Library access (ProQuest, newspapers.com) would close most gaps.
- #1, #51, #58, #59 need a contemporary report read in full (1960 Courier-Journal; 1975 and 1978 fight reports).
- #19 needs a 1963 report read in full (time 1:15 vs 2:15, and the date, result and method, which now rest on the 2016 heading).
- #21's time needs an official commission record if one survives.
- #60's method and round need the WBC's (or the Nevada commission's) own record of the result.
- Stoppage convention: official result as reported at the time (above). The owner may prefer the RTD convention; it is one
  field per fight (`convention` in `evidence.json`).
- The old record came from Wikipedia; BoxRec was used only as a lead and no BoxRec-copied value is cited. Whether any old-record
  value was originally copied from BoxRec into Wikipedia can't be told from here; every such value is marked "not yet verified".

## Games on verified data only (`build_games.py`)
`theme/assets/gamesdata.js` is generated from `fights.json` and `data/quotes.json`: the fight games get **only verified fights**
(the stricter rule above: a contemporary source read in full), with their verified values (unverified fields are `null`, never
the old value), and the weigh-in games get **only fights whose two weights are verified and undisputed**. Today that is
7 fights (#11, #14, #15, #16, #17, #46, #47) and 7 weigh-ins. #60 Holmes left the games in round 3: its method and round
are now disputed (Ali completed 10 rounds and didn't answer the bell for the 11th; the sources write that as RTD 10, KO 11 or
TKO after 10), so no game says "11 rounds" any more. With 7 fights, **Fight of the Day pauses** ("coming back soon"; its
minimum is 8) until one more fight is verified; Higher or Lower, Who said it?, Weigh-In and Who weighed more? play.

Each fight game has a minimum (Fight of the Day 8 fights, Higher or Lower 6, Weigh-In 5 weigh-ins, Who weighed more 5).
Below it, the game stays visible as "<game name>: coming back soon" with the current count and a link to the explorer,
instead of falling back to unverified data. Each paused panel has its own heading.

Round 2 changes (reviewer):
- **Quiz sources** follow the explorer's rule: lines that cite Wikiquote, or a Quote Investigator tag or category page, were
  dropped (8 lines; listed in `data/quotes.json` `_note`). 11 lines remain. #2's label now names the 2007 BBC page it links;
  the Hitler line cites Snopes directly (rated False, 31 Oct 2001).
- **Disputed lines are disputed:** "I ain't got no quarrel with them Viet Cong" is shown as "a version of this; the exact
  wording is disputed" and is not scored (the score is out of the scored lines).
- **No daily streaks** anywhere (Fight of the Day and the daily Weigh-In keep only that day's answers and a best score).
- **Focus** moves to the result after every answer and to the first choice on each new question (WCAG 2.4.3).
- **Latent bugs fixed:** Higher or Lower lists valid pairs instead of looping (and says so if there are none; rounds mode
  uses only fights with a verified round count); every display helper has a fallback for `null` fields; tied weigh-ins
  are left out of "Who weighed more?"; Fight of the Day says "one of the N fights verified so far" and offers as many names
  as there are distinct verified opponents (up to 8), not "61 bouts / eight names".
- **Cookie notice:** a draft line saying scores are saved on the device only is in `drafts/games/cookie-notice-line.md`
  (draft only; `legal/` is unchanged).

Tested: xUnit (games use only verified fights and values; weigh-ins verified + undisputed; no old values in unverified
fields; quiz lines cite no Wikiquote/Wikipedia/QI tag or category page; the disputed line is marked; quotes built from
`quotes.json`; no streak text; #60 absent and every game round count equals a verified round; the Impossible line names TBWA,
Lehto and Coyner and not 180 Amsterdam; QI/Popik/BBC labelled secondary and the BBC never alone behind an origin claim). `harness/games.mjs`: real data (Fight of the Day waits at 7 fights; the other four play), a paused data set (four games wait, each
under its own heading), synthetic data with nulls, a tie and equal round counts (every game plays; no "null"; Higher or
Lower reports instead of hanging; focus after Play, answer and Next; disputed line not scored); no streak text; axe clean.

Round 3 changes (reviewer):
- **"Impossible is nothing"** now follows the cited Quote Investigator article: an Adidas campaign by **TBWA** (2004); the
  passage was written by Aimee Lehto and the final line by **Boyd Coyner**. "180 Amsterdam" is gone.
- **Holmes:** no "KO, 11 rounds" anywhere; #60 is disputed and out of the games (above).
- **Secondary sources are labelled** in the quiz: Quote Investigator and Barry Popik ("secondary: quote research"), the BBC
  Sport list ("secondary: an editorial list"), Snopes and Slate. The BBC list is never the only support for an origin claim
  (a "not Ali" line); today it supports only "Ali said it" lines (tested).

Live apply: same theme deploy as the explorer. Rollback: the saved theme export.

## Games load on demand (29 Nov 2026)
The game code is the theme asset `theme/assets/gamescode.js`, not theme JS. `api-initializers/aa-games.js` (about 0.6 KB) adds it with a `<script>` only when a post has a `[wrap=aa-game]` block, so other pages never download it. `harness/games.mjs` checks that a page without a game loads neither the code nor the data, and `harness/games-csp.mjs` checks that it loads under the live nonce + `strict-dynamic` script policy.
