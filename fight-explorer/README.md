# Fight explorer: Ali's record, re-sourced field by field

The forum's Fight Record Explorer used to show a 61-fight table copied from Wikipedia. This folder rebuilds that record so
that **every field says where it comes from**. Wikipedia, BoxRec and other aggregators were used only as leads to find
contemporary reports; they are never cited. Nothing is filled in by guessing: a field without a primary source stays
marked **"not yet verified"** and shows the old value as a lead.

## Where verification stands (28 Nov 2026)

| Fights | Count | Meaning |
|---|---:|---|
| Verified | 3 | date, opponent, result, method, round, city and both weights each confirmed by a contemporary report (#46 Frazier II, #47 Foreman, #60 Holmes) |
| Partly verified | 8 | some fields confirmed (#1, #19, #20, #32, #43, #51, #58, #59) |
| Disputed | 1 | sources disagree on a field; every reading is shown with its source (#21, Liston II knockout time) |
| Not yet verified | 49 | no primary source checked yet; old values shown as leads |

Fields: 68 verified, 6 corrected, 1 disputed, 596 not yet verified (11 fields × 61 fights). All 70 quotes were re-checked
verbatim against the source text as read (`verify_quotes.py`).

**Verification is incomplete.** It covers the fights with freely readable New York Times archive pages and a few other
reports. The 1960–63 undercard fights, most 1966–77 fights and most weigh-ins still need sources (see "Open points").

### What the sources changed

| Fight | Field | Old record | Contemporary source says |
|---|---|---|---|
| #20 Liston I (1964) | method / round | RTD 6 | **TKO 7**: "scored as a technical knockout in the seventh round" (NYT, 26 Feb 1964; AP the same) |
| #20 | venue | Convention Center | **Convention Hall** (NYT) |
| #21 Liston II (1965) | knockout time | 2:12 | **Disputed**: 1:00 official timekeeper's figure vs 1:54 from the TV film (both NYT, 27 May 1965); 2:12 matches neither |
| #21 | venue | Civic Center | **Central Maine Youth Center** (NYT) |
| #19 Cooper I (1963) | stoppage time | 2:15 | **1:15**: "sent to his corner after 1min 15sec of the 5th round" (The Times, reprinted 2016). One source only |
| #60 Holmes (1980) | city | Paradise, Nevada | **Las Vegas** (NYT dateline) |
| #1 Hunsaker (1960) | weights | 192 / 186 | not used: a Courier-Journal text seen only via an aggregator gives them the other way round |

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

Field statuses: **verified** (source agrees with the old record), **corrected** (source contradicts it; the source's value
is used and the old one kept visible), **disputed** (sources disagree; no single value, every reading shown with its
source), **unverified**. A fight is *verified* only when all core fields and both weights are verified or corrected.

## Tech
- Python 3 (build, quote re-check), static JSON (no server needed for the forum)
- .NET 8 minimal API + xUnit (15 tests: data integrity and the API over HTTP)
- Playwright + axe-core harness that runs the real theme explorer code in a browser
- GitHub Actions: `.github/workflows/fight-explorer.yml`

## How it's tested
- `python3 fight-explorer/build.py --check`: outputs match the evidence (CI).
- `python3 tools/check_record.py`: explorer still matches the old record except where a source corrected it; 61 fights, 56-5.
- `dotnet test fight-explorer/AliArchive.Fights.sln`: 61 fights 1–61; 56-5; every checked field cites a known source with a
  short quote; no aggregator is ever cited; disputes carry ≥ 2 readings each with its own source and no single value;
  corrected fields keep the old value; fight status follows its fields; weights plausible; stats and the explorer asset
  agree with the data; the API filters, 404s and 400s. A seeded Wikipedia source makes the aggregator test fail.
- `node fight-explorer/harness/check.mjs`: 61 rows, 49 "Not yet verified" badges, the disputed time shows both readings,
  the status filter works, no horizontal scroll at 320 px, axe WCAG 2.2 AA clean (14/14 checks).
- `python3 fight-explorer/verify_quotes.py --cache <dir>`: every quote found verbatim in the source text as read
  (70/70). The cached texts are not committed (other publishers' copyright); only short quotes are.

## Apply to the live forum (not done; for the owner)
1. Merge, then deploy the theme as usual (`./deploy_theme.sh pre-explorer-sources`): it uploads the new `explorerdata`
   asset and the explorer JS/CSS. No database or post changes.
2. Check the explorer topic: the coverage line, the "Sources" column and a disputed row (#21).
Rollback: re-import the theme export the deploy script saved (`backups/theme/theme2-pre-pre-explorer-sources.zip`).
The API is optional and is not deployed by this PR.

## Open points
- 49 fights have no primary source yet. Freely readable archives tried: NYT archive pages (good for big fights; the
  `nytimes.com/…/archives/` pages block automated reading, so only search-index excerpts were used for those), Chronicling
  America (loc.gov blocks automated reading from this machine). Library access (ProQuest, newspapers.com) would close most gaps.
- Weights are verified for 3 fights only (+ Liston's 218 lb in #20). The old `weighins.csv` (Wikipedia infoboxes) is not used.
- #19's 1:15 rests on one source; #21's time needs an official commission record if one survives.
- "Here"/dateline-derived cities and "last night"-derived dates are marked `derived` in `fights.json`.

## Games on verified data only (`build_games.py`)
`theme/assets/gamesdata.js` is now generated from `fights.json`: the fight games get **only verified fights**, with their
verified values (unverified fields are `null`, never the old value), and the weigh-in games get **only fights whose two
weights are verified and undisputed**. Today that is 3 fights (#46, #47, #60) and 3 weigh-ins
(212/209, 216½/220, 217½/211½ lb), all from NYT reports of the time.

Each fight game has a minimum (Fight of the Day 8 fights, Higher or Lower 6, Weigh-In 5 weigh-ins, Who weighed more 5).
Below it, the game shows "Coming back soon" with the current count and a link to the explorer, instead of falling back
to unverified data. So **today the four fight games are paused**; "Who said it?" (quotes, sourced separately) still plays.
They come back on their own as `evidence.json` grows and `build_games.py` is re-run.

Tested: xUnit (3 more tests: only verified fights and values, weigh-ins verified + undisputed + equal to the cited
figures, no old values in unverified fields); `harness/games.mjs` (real data: 4 games wait, quotes play; synthetic
verified-shaped data with nulls: all 5 games start and play, no "null"/"undefined" on screen, no page errors, axe clean).

Live apply: same theme deploy as the explorer; note that it pauses four games on the live forum until more fights are
verified. Rollback: the saved theme export.
