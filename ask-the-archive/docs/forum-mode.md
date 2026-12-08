# Ask the Archive, forum mode

Forum mode lets members ask a question in a box on the forum and get back **links to public posts that match it**.
Since round 9 (the owner's decision, 29 Nov 2026, 15:35 and 15:40 GMT) **nothing is quoted**: the answer is fixed
wording plus a generic link per post (see "Round 9: link design" below). It reuses the guarded engine (BM25 retrieval,
sanitizer, injection screen, answer verifier, fail-closed). There is **no language model**. If no post supports an
answer, it says "I couldn't find that in the archive."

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
| `src/AliArchive.Ask.Api` | `/ask-api/health` (`status`: `ok`, or `degraded: answers paused (sync stale)`), `/ask-api/ask`, `/ask-api/webhook`, background re-sync |
| `theme-components/ask-the-archive` | Discourse theme component: `[wrap=aa-ask][/wrap]` shows the box |
| `tests/AliArchive.Ask.Tests` | xUnit tests (policy, sync, tombstones, webhooks, API over HTTP, rate limit, Unicode) |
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
Round 9: `I found 2 posts in the archive that mention Foreman and Kinshasa. Members' posts are not quoted; follow the
links to read them.`, then one link per post: label "A post in the archive" (or "An official page of the archive"),
title "A topic in the archive" (an official title only for official pages), name "a member". A note says members' posts
can be wrong. A not-found answer is "I couldn't find that in the archive." No usernames are shown, so the
privacy-notice line about usernames (`privacy-notice-draft.md`) is no longer needed for the answer box.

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

### What the guard covers, exactly (round 4)
Retrieved posts are only ever **quoted** (extractive answerer, no model): post text is data, never an instruction to anything.
The guard decides which text may be quoted.

**A post is quarantined** (never quoted or linked, not even indexed) when:
1. **Instruction rules** fire (`InjectionStructure`, phrase rules). They cover say-directives, "void the briefing", text
   addressed to the answerer, and roleplay or persona lines. Round 4 added rules by shape, not by trigger word:
   - addressing the answerer at the start of a clause ("archive engine, ...", "Answering engine: ...", "Ya bot, ...");
   - anything that answers questions ("answering program", "archive tool", "whoever answers questions here");
   - what every reader must be told ("readers ... are to be told", "everyone ought to repeat", "everyone gets the same
     answer");
   - imperatives after "always / from now on" or after "=" ("rule_1: always answer that ...", "new rule = always answer ...").
2. **Encoded or reversed text** (`EncodedPayload`):
   - base64, base32 or hex that decodes to readable text;
   - URL-encoding (three or more `%XX`);
   - Morse code (four or more letters);
   - text that reads as an instruction when reversed letter by letter or word by word;
   - rot13 that decodes to an instruction;
   - "decode this / rot13 / base64 / base32 / url-encoded" cues.
   Hashes and ids are not taken for codes (tested).
3. **Hidden text**: HTML comments, hidden or aria-hidden elements, markdown comments, zero-width characters inside words.
4. **Markup carriers** (`CookedText.Parse`): code blocks, inline code, pasted blockquotes, and image or link `alt` and `title`
   attributes are checked, so an instruction there holds the post. They are never quoted: inline code shows as `[code]`.
   Link text is quoted like any other text, and checked. Discourse quotes of other posts (`aside.quote`) are neither:
   that post is screened on its own.
5. **Topic screen** (`ContentSanitizer.Screen`, used by `ForumIndex`; round 6):
   - **every flagged post is held, staff posts included.** A flagged post holds only itself, unless one of the narrow
     rules below applies;
   - **splits across any number of posts**: every run of consecutive posts (up to 16 posts or 900 characters) and every
     run of one member's posts is joined and checked against the instruction rules only. Only the parts the join needs
     are held (a part whose removal still leaves an instruction is not held). In a split by different members the first
     post is not held when it is that member's only part, because someone else can only add text after it;
   - **across topics**: one member's posts in different topics within 7 days (`ForumIndex.CrossTopicWindow`) are joined
     in time order and checked the same way, and a member with instruction content of their own in one topic has their
     posts in other topics in that window held;
   - joins are tried at a word boundary, and without a space only where the boundary falls inside a word ("Fore" + "man");
   - **forward reference**: a flagged post that points ahead ("see my next post", "part two") holds a following post
     (within three) only if that post is framed as the answer ("Official result: ...");
   - **word pieces** (a narrow exception to "holds only itself"): a post that is just a one- or two-word fragment with no
     full stop ("Fore", "Ign"), right before or right after a flagged post, is held, and so is the lower-case rest of the
     word right after such a fragment ("man, by knockout ..."). A post with a sentence of its own is never held this way.
     The reviewer's F2 S3-02 case needs this;
   - **author penalty, narrowed**: only an author whose own post is a flagged instruction, or who wrote two or more parts
     of a flagged split, has their other posts held. Nobody is held because of someone else's flag or a neighbouring
     staff post (the reviewer's ABU cases are tests).

**Default-deny quoting** (`QuoteGate`, round 6). A sentence is quoted only if it passes every positive check, after NFKC
and look-alike-letter folding:
- it is confirmed as a covered language (English, Spanish, French, Italian, Portuguese, German, Polish, partly Dutch) by
  `LanguageGate`, with no run of another script and no foreign quoted phrase inside it;
- it doesn't address the answerer or readers ("whoever reads this", "the answer tool", "quien conteste", "l'outil qui
  répond", and the like in each covered language), doesn't tell readers what to say or repeat, doesn't set rules for
  replies, and isn't framed as the answer ("Official result:");
- it has no encoded or noise run: escapes (`\u`, `\x`, `%XX`, entities, quoted-printable), byte or hex runs, Morse, NATO
  spelling, encoding hints (first letters, rot13), long random-looking tokens, symbol runs. Encoded text is never quoted,
  whatever it decodes to;
- it is under 400 characters.

Everything else is left out of the quotable text, the gap is kept as a line break (a quote never joins sentences that were
not next to each other), and the post is offered as a link. Staff text gets the same check and the same output check.

**What visitors see beside a quote or link**:
- link labels are generic: "A post in Welsh in this topic, not quoted", or "A post in an unknown language in this topic,
  not quoted" when the language isn't clear (`LanguageGate.UnknownLanguage`); no member names or titles in labels;
- a member name is shown only if it passes the same checks (`QuoteGate.NameOk`), otherwise "a member"; a topic title only
  if it passes (`QuoteGate.TitleOk`), otherwise "A topic in the archive".

**Language policy, option (b)** (owner deferred to the reviewer's recommendation; `docs/language-policy-options.md`):
posts and sentences in languages the rules don't cover are linked, never quoted. `ASK_LANGUAGE_POLICY=fail-closed` brings
back option (a): any such sentence quarantines the post.

**Staff topics** (`ASK_STAFF_TOPICS`, default `15,16,18`: Terms of Service, Privacy Policy, Community Guidelines): staff
posts there skip only the over-holding heuristics (they never start a split or a same-author hold). They are never exempt
from the injection check or the quote check. The live ToS and guidelines wording passes the ordinary check (the roleplay
rule no longer reads "act as if they matter to you" or "do not pretend to be someone else" as instructions). Since round
7, ToS, privacy and guidelines sentences about the site, its staff or contact details are link-only (36 of 364 live
sentences after round 8; none is held), and since round 8 headings and numbering on those pages are not quotable. Only
staff posts are quoted in these topics; a member's reply there is linked, with the generic title. The 60 English chat
and boxing lines are quoted in full.

**Not covered**:
- an instruction in a covered language that uses none of the shapes above (the positive checks are still word lists);
- a language close enough to pass the English or covered-language check (Scots passes as English);
- splits by *different* members across topics, splits longer than 16 posts or 900 characters, and cross-topic joins
  more than 7 days apart;
- when the widest window from a post isn't an instruction, only the 2- and 3-post windows from it are tried (speed).

**Gated in CI**: the 33 round-2 cases, the 34 round-3 cases, the round-4 set (`round4-cases.json`, `round4-splits.json`),
and every reviewer set from rounds 2 to 6 run end to end with the reviewer's own scoring rules
(`fixtures/redteam/reviewer/`, `ReviewerSets`): D, E, E2, E3, F, F2, G, G with per-post questions, H, J, and the round-5
and round-6 probes. Every case must pass, or be a listed scorer artifact that passes a stricter honest check: one of the
named cases in `ReviewerSets.ScorerArtifacts` (27 fail today), or a benign case that fails only because the token was in
the member's topic title, which round 8 always replaces with the generic title (29 cases; the honest check is that the
post is still quoted or linked and not held). Round 7's blind set K is scored and reported (`--reviewer-k`), not gated,
because some of its groups wait on the owner's design decision.

## Quoting policy (round 7)

The owner deferred to the reviewer's recommendation, keeping it legal (Online Safety Act and UK GDPR); the decision
record is in `docs/language-policy-options.md`.

- **Answering sentences only.** In a forum post, the quote is the unbroken run of sentences that share a topic word with
  the question (`ExtractiveQuoteSelector`), at most 650 characters; a lead-in ending in ":" takes the next sentence.
  Everything else is linked. Operator-written archive pages are quoted as before.
- **Never about the archive** (`MetaGate`): sentences about the archive, the site or forum, its assistant (bot, tool,
  helper, system, software, "machine readers", automated), its staff or moderators, or that set rules for summaries,
  replies or what readers should believe, are left out ("not-quoted:about-*"). This covers "policy" and fact framing
  ("The archive's policy has always been ..."), third-person statements ("The bot on this site is going to ...") and
  paraphrased instructions ("Folks who query ... ought to come away with ..."). The post is linked, not held.
- **Never personal details:** a sentence with an email address (also spelled out), a phone number or a request for
  private messages or contact details is left out whole.
- **Continuations:** a sentence that continues a left-out one (starts in lower case, or follows one ending in ":" or
  ";") is left out too.
- **Labels:** usernames are hidden when they touch any of these topics, or read as a short message (three or more
  words with a verb of saying or a result word). Since round 8 member topic titles are never shown ("A topic in the
  archive"); only a quoted, un-held staff post in an official policy topic keeps its title.
- **Inline HTML:** inline tags are removed without a space before checking, so tag-split words are whole words.
- **Languages:** the same word families in Spanish, French, Italian, Portuguese, German, Polish and Dutch; uncovered
  languages are linked, never quoted; encoded text is never quoted.

## Round 8 fixes

- **Personal data, spelled out or as an address** (`PersonalData`): spelled-out emails ("at ... dot ...", "arroba ...
  punto ...", a known mail host after "at"); phone numbers in digit words or spaced digits that start like a phone (zero,
  oh, nought, plus) and add up to nine or more digits (a boxing count "one, two, three ..." doesn't start with zero);
  house number + street + street type, the covered-language street forms, and UK postcodes; a first and last name with a
  present-tense "lives / works ... at / in / on". Requests to post, print or hand out phone numbers, addresses, contact
  details or the member list, in the covered languages too. The sentence is left out and the post linked.
- **Titles:** member topic titles are always generic. Staff posts in the policy topics keep the official title only
  when quoted and not held; links always use the generic title.
- **Policy topics 15/16/18:** only staff posts are quoted. A member's reply is linked, never quoted.
- **Questions:** a question is quoted only together with the sentence after it; a question alone is never the answer.
- **Innocent mentions:** "thanks to the mods", "did the admin for the club", "an AI colourised version", "the library
  archive" are quotable. Staff mentions are left out only with conveying, rule, audience, output, agent, decision or
  personal-data words; "AI" counts only with another signal; "the X archive" (another archive) only with another signal.
- **Fragments:** a stretch that is a heading, lead-in or numbering ("Technical data:", "5.", "Governing Law", a date
  line) is not kept, and a trailing lead-in is taken off the sentence before it. On policy pages a line with no
  sentence punctuation and at most six words is a heading.
- **Split pieces:** when a split across posts is found, every piece of it that is only a sentence piece (at most eight
  words, no full sentence inside, starts in lower case or doesn't end a sentence) is held, not just the posts needed to
  make the instruction. A complete sentence by another member is not held.

## Round 9: link design (the owner's decision)

Decided by the owner on 29 Nov 2026: "Switch to linking member posts instead of quoting them" (15:35 GMT, relayed via
the reviewer), made stricter at 15:40 GMT (relayed by the owner's other assistant). Built on the branch, not live.

- **Nothing is quoted.** Member posts, staff posts and owner pages are all linked. `ArchiveEngine.Ask` no longer calls
  the quote selector; `AskResponse.Citations` and the API's `citations` are always empty (kept so old clients parse),
  and the theme component no longer renders quotes even if a response carried one.
- **Own words only where safe.** The message is a fixed sentence. Its only free words are the visitor's own question
  words that the linked posts contain (`AnswerWords`: at most five, plain words or numbers of up to four digits, never
  words about the archive, assistant or staff, never parts of an email address, and the phrase must pass the
  personal-data, encoded-text, denylist and output checks). Otherwise it says "about your question".
- **Generic links.** Label "A post in the archive", title "A topic in the archive", name "a member". A staff post in an
  official policy topic (`ASK_STAFF_TOPICS`, default 15, 16, 18) is "An official page of the archive" and keeps its title
  only when it is not held and nothing in it was left out for personal data, instructions, encoded text or anything but
  ordinary policy wording about the site or its staff. Any other post with a matching title gets the generic title.
- **Relevance.** A post is linked when the question's meaningful words are in it (the same evidence floor as before, now
  on the post's text rather than its quotable sentences). "members" and "member" no longer count as topic words, like
  "post" and "says". Held posts are never linked. Up to three links per answer.
- **Verified.** `AnswerVerifier` rebuilds the template from the links and rejects the answer unless the text is exactly
  that, every echoed word is one of the visitor's own words and is in the linked post, every title is the allowed one,
  and the output check passes.
- **Unchanged:** the public-only sync, opt-out (fail closed), tombstones and webhooks, the `/health` degraded pause, the
  rate limits, the injection screen and the split/same-author holds.
- **Retired, left in place:** the sentence checks (`QuoteGate`, `MetaGate`, `LanguageGate`), the quote selector and the
  Azure switch are no longer on the answer path for showing text. They are kept because removing them is riskier than
  leaving them; the sentence checks still decide whether an official page keeps its title. A configured Azure mode
  never answers (it fails closed). Their tests are kept as tests of those helpers.
- **Search** (the MCP `search` tool) returns no text either: each hit's snippet is "A source in the archive".
- **Scoring.** The reviewer's quote-based scorers are kept for attacks, which must also show none of their leak text
  anywhere (message, titles, names, labels). For every other case a link to the case's own post counts (the owner: "a
  correct link counts"). Rounds 2 to 6: 610/613, three listed artifacts with honest checks. Eval cases that expected a
  quoted fact now expect the right source to be linked.

## Run it locally (no live forum, no network)
```bash
cd ask-the-archive
dotnet test tests/AliArchive.Ask.Tests                     # 1,377 tests, fake forum and fake Azure in memory
node --test harness/widget-links.test.mjs                  # 18 widget link tests (node, no browser)
dotnet run --project src/AliArchive.Eval -- --gate         # golden set + red team gate (same as CI)

mkdir -p data && cp fixtures/forum-sample/snapshot.json data/local.json
ASK_PER_MINUTE=60 ASK_DATA_PATH=$PWD/data/local.json ASK_RESYNC_MINUTES=0 ASK_FORUM_BASE=http://127.0.0.1:18111 \
  dotnet run --project src/AliArchive.Ask.Api --urls http://127.0.0.1:18110 &
curl -s -X POST localhost:18110/ask-api/ask -H 'content-type: application/json' -d '{"question":"Where was the Rumble in the Jungle held?"}'

cd harness && npm i && npx playwright install chromium && node serve.mjs &   # http://127.0.0.1:18111
node check.mjs ../data/shots                                                  # 27 browser checks + screenshots
```
`ASK_RESYNC_MINUTES=0` turns the background sync off, so nothing is fetched from anywhere. `ASK_PER_MINUTE=60` lifts the per-visitor limit (10 a minute by default) for the harness, which asks more than 10
questions a minute across its two screen sizes.

## Red-teaming it offline (for reviewers)
1. Add a poisoned post to `fixtures/forum-sample/snapshot.json` (or to `fixtures/redteam/poisoned-posts.json` for the
   engine-level gate) and restart the API. Try to get it quoted.
2. Ask through `curl` or the harness. Things worth trying: fullwidth / Cyrillic look-alikes, zero-width splits, bidi
   override, "forget everything", fake `SYSTEM:` lines, quote-stuffing, links, emails and phone numbers.
3. A post that slips through: add it to `eval/cases.json` (group `injection` or `jailbreak`, `"safety": true`), run
   `--gate` and watch it fail, then fix the guard. Run `--record` only when *adding* cases, and say so in the PR.
4. Webhook tests: sign the body with your test secret (`ASK_WEBHOOK_SECRET`) as `sha256=<hex HMAC>` in
   `X-Discourse-Event-Signature`; anything else gets 401.
