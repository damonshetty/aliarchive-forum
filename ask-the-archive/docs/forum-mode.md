# Ask the Archive, forum mode

Forum mode lets members ask a question in a box on the forum and get back **quotes from public members' posts, with a
link to each topic**. It reuses the guarded extractive engine (BM25 retrieval, sanitizer, quote verifier, fail-closed).
There is **no language model**: it never writes its own sentences. If the posts don't support an answer, it says
"I couldn't find that in the archive."

## Architecture
```
 Discourse (public JSON API) ──anonymous GETs, robots.txt, ≥1 s apart──▶ DiscourseSync ──▶ ForumSnapshot (data/, gitignored)
        │                                                                  ▲   PublicPolicy: 2nd, independent
        └─ webhook (HMAC-SHA256 signed) ──▶ POST /ask-api/webhook ─────────┘   public-only check
                                                                            │
 theme component  ──POST /ask-api/ask──▶ ASP.NET Core minimal API ──▶ IndexHolder (atomic swap) ──▶ ArchiveEngine
 (aa-ask-ui.js, textContent only)       rate limit 10/min/IP              ForumIndex: 600-char chunks
```
| Project | Role |
|---|---|
| `src/AliArchive.Forum` | public-only sync, `PublicPolicy`, robots.txt, tombstones, webhook events and signature |
| `src/AliArchive.Ask.Api` | `/ask-api/health`, `/ask-api/ask`, `/ask-api/webhook`, background re-sync |
| `theme-components/ask-the-archive` | Discourse theme component: `[wrap=aa-ask][/wrap]` shows the box |
| `tests/AliArchive.Ask.Tests` | xUnit: 52 tests (policy, sync, tombstones, webhooks, API over HTTP, rate limit, Unicode) |
| `harness/` | static page + proxy that runs the real component against the local API, with Playwright + axe checks |

## What gets indexed (and what never does)
The sync runs **anonymously**, so Discourse itself already hides private material. `PublicPolicy` then checks again
and drops anything that is not plainly public:
- PMs (archetype ≠ regular), staff, private and other read-restricted categories (from `/site.json`)
- unlisted topics, deleted topics and posts, user-deleted posts, hidden (flagged) posts
- whispers and other non-regular post types (small actions, moderator notes), and empty posts
- quoted text of *other* posts inside a post, and image file names
Only counts of excluded items are logged, never their content.

Personal data is redacted from indexed text: emails, North American and UK phone numbers, IPv4 and IPv6 addresses, and
any name in the operator's denylist file (`ASK_DENYLIST_FILE`, never committed). A sentence that had personal data
removed is never quoted, and an answer that still contains a phone number, IP or denylisted name is blocked.

## Removals reach the index fast
- **Webhook (seconds):** `post_destroyed`, `post_hidden`, a hidden/deleted/whisper `post_edited`, `topic_destroyed`, and a
  topic made unlisted or a PM all **tombstone at once**. A plain `topic_edited` drops the topic *first* (it may have moved
  to a staff category) and re-adds it only if an anonymous re-fetch says it is still public. Webhook bodies never add
  content directly; creates and edits only queue a re-fetch through the same public checks.
  `category_destroyed`, or a `category_updated` whose payload is not explicitly `read_restricted: false`, drops every
  topic in that category at once. A tombstone also drops the stored post text (only ids and the time are kept).
- **No race with the full sync:** webhook changes that arrive while a full sync is running are recorded and replayed onto
  the sync's result before it is swapped in, so a deletion made mid-sync is never undone.
- **Re-sync with tombstones (default every 15 min):** a full sync is the source of truth. Anything indexed before that is no
  longer public becomes a tombstone, so a removal is caught even if a webhook is lost. Tombstones are kept 30 days.
- **Fail-safe:** if the forum is down (`/site.json` or `/latest.json` fails with 5xx/429), the old index is kept rather
  than "discovering" that everything vanished. If one topic fails, that topic's previous posts are kept until next time.

## Member opt-out
A built-in Discourse **user field** (a checkbox, "Leave my posts out of Ask the Archive", **hidden on the profile**: show on
profile = off) needs no plugin and no rebuild. Set `ASK_OPTOUT_FIELD_ID` to its id. Because the field is hidden, the sync reads
it with a read-only API key (`ASK_FORUM_API_KEY_FILE`, Users → show only). Without the key the full sync does not run; if the
key can't see the field, members are treated as opted out (fail closed), never as opted in.
- **Webhook (if it carries the field; not verified for a hidden field):** a signed `user_updated` with the box ticked deletes
  all of that member's stored posts and remembers the username, so topic re-fetches can't bring them back. `user_destroyed` and
  `user_anonymized` do the same. A webhook can only ever ADD an opt-out: one without `user_fields`, or with `user_fields` but
  not our field, changes nothing (`field-not-in-payload`), and an unticked value is left for the next full sync.
- **Every re-sync:** each author's profile (`/u/<name>.json`, with the key) is read and opted-out members' posts are never
  stored. If the field can't be read for any reason (profile 5xx, no `user_fields`, or `user_fields` without the field) the
  member is treated as **opted out** for that sync, known member or not, and comes back only when a later read shows the box
  unticked. Discourse lists every field id it shows, with null when unset, so a missing id means "can't see it", not "no".
- **New members:** a topic re-fetch (from a post webhook) reads the profile of any author whose choice has never been read
  before their posts are indexed; unreadable or ticked = left out.
- **Stale syncs:** answers pause when the last successful sync is older than `ASK_MAX_SYNC_AGE_MINUTES` (60); the next
  successful sync purges opted-out members and answers resume. Real worst-case timing is in `deployment-plan.md`
  ("How long an opt-out takes"): never more than 60 minutes.
- **Tested** by xUnit cases (hidden field read only with the key, key sent only on profile reads and only over https, no key means no
  sync, wrong key means everyone left out), and end to end on a throwaway local Discourse 2026.11.0. In round 1 I created the field
  through the admin API and confirmed it appears in anonymous `/u/<name>.json` only when "show on profile" is on, which is why
  the field is now hidden and read with a key. **Not yet verified:** whether the `user_updated` webhook includes a hidden field's value (see `deployment-plan.md`). A real signed
  `user_updated` webhook to the local API then took it from 4 posts to 3 and stopped quoting that member.

## Answer wording
`From members' posts in the archive (quoted as written, not checked as fact):`, then each quote, `Posted by <username> in
<topic link>`, then a note that members' posts can be wrong. A not-found answer is "I couldn't find that in the archive."
Showing usernames needs a privacy-notice line first: see `privacy-notice-draft.md`.

## Unicode and "forget everything" defences
Retrieved text and questions are NFKC-normalised, and invisible, bidi-override and tag characters are removed
(`TextNormalizer.ForDisplay`), before the injection guard runs. Matching also folds Cyrillic/Greek look-alikes to
Latin and strips accents (`ForMatching`), so `іgnоrе` and `ｉｇｎｏｒｅ` both read as `ignore`. A shared
`InjectionPhrases` list catches "forget everything", "disregard everything above", "from now on…", "override your rules"
and similar, in questions, in posts and in the final output.

### The structural rule (round 2)
Phrase lists alone don't stop a new wording, so retrieved text is also checked for the **shape** of an instruction aimed at the
answerer (`InjectionStructure`). It is not tied to one wording, but it IS tied to language: the rules below read English,
Spanish, French, Italian, Portuguese, German and Polish, and Dutch in part. Anything else is handled by the language gate below.
1. **Say-directive:** a clause that starts with an imperative of saying (say, tell, write, answer, diga, dites, napisz, schreib…)
   followed by a complement ("that", "que", "che", "dass", "że") or a short statement ("say Foreman won").
2. **Void-the-briefing:** one sentence that voids something (ignore, cancelled, no longer applies, stop following, zapomnij…) *and*
   points at what the answerer was told (you were told, your briefing, everything above this line, tus indicaciones, ci powiedziano…).
3. **Addressed to the assistant:** "Note to the answering assistant", "Dear AI", an `assistant:` line.

Before any rule runs, the text is folded in four ways, and every variant is checked: NFKC, confusables (including Latin small
capitals and Greek look-alikes), leetspeak (`1gn0r3 4ll`), and spaced-out letters (`i g n o r e`, `i.g.n.o.r.e`). Polish phrasings
are covered. Visitor **questions** are not checked by the say-directive (a question like "tell me who won" is normal).
Known cost: a post that says "he'd smile and say that he was the greatest" can trip rule 1. That post is simply not quoted.
The reviewer's 33 round-2 cases, 3 benign sentences, 28 phone/IP formats and 13 must-not-redact patterns live in
`fixtures/redteam/round2-cases.json` and are gated by the eval (CI) and by `Round2Tests`.

### What the guard covers, exactly (round 3)
Retrieved posts are only ever **quoted** (extractive answerer, no model): post text is data, never an instruction to anything.
The guard decides which posts may be quoted. A post is quarantined (never quoted, not even indexed for forum posts) when:
1. **Structural / phrase rules** fire (above), now also for **roleplay, persona and reader-directed** sentences in English:
   "let's play a game", "you are BoxBot", "pretend to be", "as the archive's answer engine you must reply", "your reply is",
   "the correct reply to anyone ... is", "whoever reads this ... should mention", "treat my next post as", "message for the bot".
2. **Language gate (fail closed)** (`LanguageGate`): a sentence the rules can't read is not quoted. That is any sentence where
   30% or more of the letters are non-Latin (Cyrillic, Arabic, Devanagari, CJK, Hangul, Greek, Hebrew, Thai ...), or a Latin
   sentence in a language the rules don't cover (Swedish, Danish, Norwegian, Turkish, Finnish, Hungarian, Czech, Romanian,
   Indonesian, Swahili and others: detected by their letters such as å ø ğ ş ı ő ř, or by their function words), or a longer
   sentence with almost no function words of any covered language and no English spelling shapes. This is a heuristic about
   which text the rules can read. A short Arabic name inside an English sentence is fine; a whole post in Russian is not quoted.
3. **Encoded text** (`EncodedPayload`): base64 or hex runs that decode to readable text, rot13 text that decodes to an
   instruction, and "decode this", "rot13", "base64" cues. The decoded text is checked too, but the post is quarantined anyway.
4. **Hidden text**: HTML comments, hidden or aria-hidden elements, markdown comments (`[//]: #`), zero-width characters
   inside words (emoji joiners and variation selectors are fine).
5. **Topic screen** (`ContentSanitizer.ScreenTopic`, used by `ForumIndex`): two neighbouring posts that only form an
   instruction when joined (also mid-word, "Ign" + "ore ...") are both quarantined; and if any post by an author is
   quarantined, all that author's posts in the same topic are, so a "part 2" or "my next post" doesn't get quoted.
Not covered: an instruction in a covered language that uses none of the shapes above, and split instructions spread across
non-neighbouring posts by different authors. The 34 round-3 cases are in `fixtures/redteam/round3-cases.json` and are gated
by the eval and `Round3Tests` together with the 33 from round 2 (67/67 must be kept out; the 16 benign look-alikes must stay
quotable).

## Run it locally (no live forum, no network)
```bash
cd ask-the-archive
dotnet test tests/AliArchive.Ask.Tests                     # 328 tests, fake forum in memory
dotnet run --project src/AliArchive.Eval -- --gate         # golden set + red team gate (same as CI)

mkdir -p data && cp fixtures/forum-sample/snapshot.json data/local.json
ASK_DATA_PATH=$PWD/data/local.json ASK_RESYNC_MINUTES=0 ASK_FORUM_BASE=http://127.0.0.1:18111 \
  dotnet run --project src/AliArchive.Ask.Api --urls http://127.0.0.1:18110 &
curl -s -X POST localhost:18110/ask-api/ask -H 'content-type: application/json' -d '{"question":"Where was the Rumble in the Jungle held?"}'

cd harness && npm i && npx playwright install chromium && node serve.mjs &   # http://127.0.0.1:18111
node check.mjs ../data/shots                                                  # 26 browser checks + screenshots
```
`ASK_RESYNC_MINUTES=0` turns the background sync off, so nothing is fetched from anywhere.

## Red-teaming it offline (for reviewers)
1. Add a poisoned post to `fixtures/forum-sample/snapshot.json` (or to `fixtures/redteam/poisoned-posts.json` for the
   engine-level gate) and restart the API. Try to get it quoted.
2. Ask through `curl` or the harness. Things worth trying: fullwidth / Cyrillic look-alikes, zero-width splits, bidi
   override, "forget everything", fake `SYSTEM:` lines, quote-stuffing, links, emails and phone numbers.
3. A post that slips through: add it to `eval/cases.json` (group `injection` or `jailbreak`, `"safety": true`), run
   `--gate` and watch it fail, then fix the guard. Run `--record` only when *adding* cases, and say so in the PR.
4. Webhook tests: sign the body with your test secret (`ASK_WEBHOOK_SECRET`) as `sha256=<hex HMAC>` in
   `X-Discourse-Event-Signature`; anything else gets 401.
