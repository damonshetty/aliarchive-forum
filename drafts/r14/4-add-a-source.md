# Idea 4: 'add a source' plan (DRAFT; read-only check)

**Status:** draft only. No tag has been created and nothing has been posted.

## Read-only check (2 Nov 2026)
I read every topic in Fight Record & Stats (category 5, 44 topics, anonymous API). The 19 fight threads below have **no fact source** in their opening post. Topics 28, 29 and 35 link only to their photo credits (Wikimedia Commons, LoC). The newer threads (73–79, 88–97) already have a Sources section.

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
- Name: `needs-source` (staff-only tag group, so members can't add or remove it).
- Removed by staff once a source has been accepted.

## Staff list query
- Tag list: `/tag/needs-source`
- Search: `tags:needs-source category:fight-record-stats order:latest`
- Optional saved Data Explorer query (needs the plugin, read-only):
```sql
SELECT t.id, t.title FROM topics t JOIN topic_tags tt ON tt.topic_id=t.id JOIN tags g ON g.id=tt.tag_id
WHERE g.name='needs-source' AND t.deleted_at IS NULL ORDER BY t.id
```

## Reply prompt (staff post one reply per tagged thread)
> **Help source this thread.** The facts above (date, result, round, venue) match our fight record, which comes from Wikipedia's list of Ali's professional fights. We'd like a source for this specific fight. If you know a reliable one (a contemporary newspaper report, BoxRec, or a book with a page number), reply with the link or reference. Staff will check it and add it to the opening post, credited to you.

## Better fix to weigh up first
The facts in these 19 threads come from the same Wikipedia record as threads 73–97. Staff could add that Wikipedia source in one edit pass, so the prompt would be for *extra* sources (contemporary reports), not missing ones. That needs a separate approval to edit live posts.

## Review notes (pass 1)
- I checked the photo-only links by hand for /t/28, /t/29 and /t/35. They are Commons and LoC credits, not fact sources, so those threads are on the list.
- The tag group must be staff-only, or members could remove the tag themselves.
