# Idea 4: 'extra sources wanted' plan (DRAFT v2; read-only check)

**Status:** draft only. No tag has been created and nothing has been posted.

## The counts, reconciled (read-only check, 2 Nov 2026)
- **61** professional fights (fight record CSV, record explorer and /t/22, all matching; 56-5).
- **44** topics in Fight Record & Stats (category 5) = **36 fight threads** + **8 hubs/other** (/t/7 about, /t/22 full record, /t/40 famous fights, /t/67 Ali in numbers, /t/68 explorer, /t/71 glossary, /t/107 opponents A–Z, /t/108 around the world).
- The 36 fight threads cover **39 of the 61 fights**, because 3 threads cover two fights each (/t/32 Norton I & II, /t/37 Spinks I & II, /t/76 Bugner 1973 & 1975). **22 fights have no thread of their own**, but all 61 are in the full record and the explorer.
- Of the 36 fight threads, **17 have a Sources section** and **19 don't**. Those 19 have no fact source in the opening post. /t/28, /t/29 and /t/35 link only to their photo credits.
- So "61 fight threads" (in builder-ideas.md) is wrong. Copy should say "61 fights, 36 fight threads".

## Step 1, needs the owner's yes (live post edits, not done)
Add a Sources line to the 19 threads, citing the Wikipedia professional record the facts already come from (the same format as /t/73–97). After that, every fight thread has a source, and the tag only asks for *extra* ones.

| Topic | Title |
|---|---|
| /t/23 | Clay vs Archie Moore (1962) |
| /t/24 | Clay vs Henry Cooper I (1963) |
| /t/25 | Clay vs Sonny Liston I (1964) |
| /t/26 | Ali vs Liston II – the Phantom Punch (1965) |
| /t/27 | Ali vs Floyd Patterson I (1965) |
| /t/28 | Ali vs Henry Cooper II (1966) |
| /t/29 | Ali vs Ernie Terrell – "What's my name?" (1967) |
| /t/30 | Ali vs Jerry Quarry I – the comeback (1970) |
| /t/31 | Fight of the Century: Ali vs Joe Frazier I (1971) |
| /t/32 | Ali vs Ken Norton I & II (1973) |
| /t/33 | Ali vs Joe Frazier II (1974) |
| /t/34 | Rumble in the Jungle: Ali vs George Foreman (1974) |
| /t/35 | Thrilla in Manila: Ali vs Frazier III (1975) |
| /t/36 | Ali vs Ken Norton III (1976) |
| /t/37 | Ali vs Leon Spinks I & II (1978) |
| /t/38 | Ali vs Larry Holmes – The Last Hurrah (1980) |
| /t/39 | Drama in Bahama: Ali vs Trevor Berbick (1981) |
| /t/48 | Ali vs Cleveland Williams (1966) |
| /t/49 | Ali vs Oscar Bonavena – the comeback (1970) |

## Tag
- Name: **`extra-sources-wanted`** (staff-only tag group, so members can't add or remove it).
- Applied after step 1, so it means "help us go deeper", not "this is unsourced".
- Staff remove it once a contemporary source has been accepted.

## Staff list query
- Tag list: `/tag/extra-sources-wanted`
- Search: `tags:extra-sources-wanted category:fight-record-stats order:latest`
- Optional Data Explorer query (needs the plugin, read-only):
```sql
SELECT t.id, t.title FROM topics t JOIN topic_tags tt ON tt.topic_id=t.id JOIN tags g ON g.id=tt.tag_id
WHERE g.name='extra-sources-wanted' AND t.deleted_at IS NULL ORDER BY t.id
```

## Reply prompt (an invitation; better used through the monthly thread, idea C, than as 19 replies at once)
> **Got a contemporary report or book page for this fight?** The basics above come from Wikipedia's record of Ali's professional fights. If you have a newspaper report from the time, a book (with the page number) or a BoxRec entry, we'd love to add it. Reply with **a link, or a short quote with the reference**. Please don't paste or scan whole articles or book pages. Staff will check it and add it to the opening post, credited to you.

## Review notes
- v1: confirmed by hand that /t/28, /t/29 and /t/35 link only to photo credits.
- v2: tag renamed, the prompt reworded as an invitation, the quoting rule added, step 1 (bulk Wikipedia source) made the first step, and the 61 / 44 / 36 / 39 / 19 counts reconciled.
- v2 critical pass: if the owner says no to step 1, the tag should be `add-a-source`, and the prompt's first line must change, because it would no longer be true that a source is already shown.
