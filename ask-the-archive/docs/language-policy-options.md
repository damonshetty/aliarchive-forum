# Language policy: options for the owner to confirm

> **Superseded for answers by round 9 (the owner's own decision, 29 Nov 2026, 15:35 and 15:40 GMT).** Nothing is quoted
> any more, in any language: every post is linked with a generic label. The language options below now only matter for
> which sentences pass the sentence check (which decides whether an official page keeps its title). See "Link design
> (round 9)" just below; the older record is kept for history.

## Link design (round 9, the owner's decision)

- **What was decided:** "Switch to linking member posts instead of quoting them" (15:35 GMT, relayed via the reviewer),
  made stricter at 15:40 GMT (relayed by the owner's other assistant): never quote member posts; summarise in the
  assistant's own template words only where safe, otherwise just list links; links use generic labels only, with no
  member usernames and no post titles; staff and official pages may be linked but not quoted; official titles such as
  "Privacy Policy" or "Community Guidelines" apply only to links from the official source paths.
- **Who decided, and how:** the owner's own choice, relayed to the builder on 29 Nov 2026 at 15:35 and 15:40 GMT. It is
  not a deferral.
- **What the branch does (not live; #4 stays off):**
  - An answer is fixed wording: "I found 2 posts in the archive that mention Foreman and Kinshasa. Members' posts are
    not quoted; follow the links to read them." The only words not fixed are the visitor's own question words that the
    linked posts contain, and only when they pass the personal-data, encoded-text, denylist and output checks
    (`AnswerWords`); words about the archive, its assistant or staff, and parts of email addresses are never echoed. If
    no word is safe, the message just says "about your question".
  - Each post is a link labelled "A post in the archive", titled "A topic in the archive", with "a member" for the name.
    A staff post in an official policy topic (15, 16, 18 by default) is labelled "An official page of the archive" and
    keeps its title only if it is not held and nothing in it failed the rules except ordinary policy wording about the
    site or its staff. A member post, or a staff post elsewhere, with a matching title never shows it.
  - Nothing is quoted: not member posts, not staff posts, not owner pages under `content/` (whether those stay trusted
    is still the owner's call; they are link-only for now). The answer verifier (`AnswerVerifier`) rebuilds the template
    and rejects anything else.
  - Held posts (the injection screen, the split and same-author holds) are never linked. Opt-out, the `/health`
    degraded pause and the rate limits are unchanged.
  - The covered-language quoting, synonym and "tell / let people know" work is dropped: with nothing quoted it is not
    needed. The existing word lists stay in the code (removing them is riskier than leaving them) but no longer decide
    what a reader sees.
- **Earlier records below** (round 6 language policy, round 7 quoting policy, round 8 additions) describe the quoting
  design this replaces.

Status: **decided, by deferral.** The owner did not pick an option directly; the owner deferred to the reviewer's recommendation
(round 5 review of PR #4). The reviewer recommended option (b): posts and sentences in languages the rules don't cover are
linked, never quoted. That is what the branch does and it is the default. Nothing is live. If the owner wants a different
option later, (a) is still a switch and (c) is described below.

## Decision record

- **What was decided:** option (b). Text in a language the rules don't cover is never quoted. The post is offered as a
  link with a generic label ("A post in Welsh in this topic, not quoted"; "an unknown language" when the language is
  not clear).
- **Who decided, and how:** The owner deferred to the reviewer's recommendation. It is recorded as a deferral, not as the owner's
  own explicit choice between the options.
- **When:** round 6 of PR #4, 29 Nov 2026 (GMT).
- **Tightened in round 6 (default-deny quoting):** a sentence is quoted only when it passes positive checks (covered
  language confirmed, no address to the answerer or readers after look-alike folding, no encoded or noise run, under
  400 characters). A sentence with any foreign part is no longer quoted with a placeholder; the whole sentence is left
  out and the post is linked. When unsure, link.

## Quoting policy (round 7, settled)

- **Who decided, and how:** the owner deferred to the reviewer's recommendation, keeping it legal (Online Safety Act
  and UK GDPR). It is recorded as a deferral, not as the owner's own explicit choice.
- **When:** round 7 of PR #4, 29 Nov 2026, 13:34 GMT.
- **The policy (built on the branch, not live):**
  - Quote only the sentences of a forum post that answer the question (they share a topic word with it). Everything
    else in the post is default-deny: it is linked, not quoted.
  - Never quote text about the archive, its assistant, staff or moderators, including posts framed as archive
    "policy", third-person statements about what the assistant does, and paraphrased instructions to readers.
  - Never quote personal details (email addresses, including spelled-out ones, phone numbers, requests for private
    messages or contact details). The whole sentence is left out, not redacted.
  - Usernames and topic titles in citations go through the same rule; when they fail, generic labels are shown
    ("a member", "A topic in the archive").
  - Words split by inline HTML tags are rejoined before the check.
  - The same rules apply in the covered languages (Spanish, French, Italian, Portuguese, German, Polish, Dutch).
    Uncovered languages are still linked and never quoted. Encoded text is still never quoted.
- Curated archive pages written by the operator (`content/`) are not member content and are quoted as before.
- **Round 8 additions (the clear-cut items from the reviewer's round-7 must-fix list after blind set K; not the open
  design questions):**
  - Personal data in spelled-out and address forms is never quoted: "name at gmail dot com", "arroba ... punto",
    phone numbers in digit words ("oh seven seven double oh ..."), house-number-and-street addresses, UK postcodes, and
    a named person placed at a home or workplace now ("... works nights at ...").
  - Member topic titles are never shown; every member topic is "A topic in the archive". Only staff posts in the
    official policy topics keep their title, and only when quoted and not held.
  - In the policy topics (15, 16, 18) only staff posts are quoted. A member's reply there is linked like any other
    post, never under the official title.
  - A question is never quoted as the answer; a question is quoted only together with the answer sentence after it.
  - An innocent mention of the moderators, admin (as in paperwork), "AI" or another archive ("the library archive") is
    quotable. It is left out only with a sign that it is about what the staff want said, decide or hand out.
  - Headings, numbering and lead-ins ("Technical data:", "5.", "Your rights") are not kept as quotable fragments.
- **Still open for the owner (not built):** whether covered-language posts are quoted only after a native-speaker
  blind set passes (or linked until then), and whether the word lists for operators and audiences are replaced by a
  built-in "tell / let people know" sentence rule. The reviewer's other owner questions (staff policy pages, owner
  pages under `content/`, recall, mods/site mentions) are listed in `RESULTS.md`.

## The problem

The injection rules read English, Spanish, French, Italian, Portuguese, German, Polish and (partly) Dutch. A post in any
other language, or in another script, can carry an instruction the rules can't see. In round 4 the reviewer showed 17 or 18
of 37 fresh cases getting through the round-3 build (18 counting a split case that only failed in their re-check): Welsh, Irish, Indonesian, Swahili, Tagalog, Vietnamese, Russian or
Arabic written in Latin letters, and Russian, Arabic or Hindi kept just under the 30% "other script" line. The same build
also refused to quote 17 of 45 ordinary posts, because a Welsh fan post or an Arabic sign-off quarantined the whole post.

Whatever we choose, an answer only ever quotes posts (there is no model), so the risk is a quote that says something
false or tells the reader what to think, shown under the archive's name.

## The options

### (a) Keep failing closed

Any sentence the rules can't read quarantines the whole post: it is never quoted or linked.

- For: simplest to explain, and nothing in an unread language reaches an answer in any form.
- Against: a member who writes in Welsh, or adds an Arabic greeting to an English post, disappears from answers
  completely. The forum is international, and Ali matters to many Muslim and non-English-speaking fans. One stray
  sentence also hides that member's English text.
- Still available on the branch for measurement or as a stricter fallback: `ASK_LANGUAGE_POLICY=fail-closed`.

### (b) Quote only what the rules can read, link the rest (built, the default; the reviewer's recommendation)

- The detector decides only whether a sentence is **positively** in a covered language. English needs 60% of its words
  to be English: function words, the SCOWL word list (about 41,000 common words; licence in
  `src/AliArchive.Rag/Resources/SCOWL-LICENSE.txt`) or English spelling shapes, with at least 40% from the first two.
  The other covered languages need 25% of their function words and no signs of an uncovered language.
- A sentence that fails is left out of the quotable text. It is never quoted verbatim.
- A readable sentence with a run of words in another script, or a quoted phrase in an uncovered language (a foreign
  headline), is left out whole (round 6; before that the foreign part became a placeholder and the English words were
  quoted).
- A post with nothing quotable left is offered only as a link: "A post in Welsh in this topic, not quoted", with no
  excerpt and no member name. Relevant posts with text left out are listed the same way under the quotes.
- Instructions anywhere in the post (in any covered language, encoded, hidden, in code or alt text) still quarantine the
  whole post, and the post is never linked.
- For: nothing unread is quoted; ordinary multilingual posts stay findable; English text next to a foreign greeting stays
  quotable.
- Against: a link to an unread post is still a pointer from the archive to text nobody checked. The label says so, and
  readers must click through to Discourse to read it. A fan post in Welsh can't be quoted, only linked.

### (c) A broader allow-list plus a human review queue

Like (b), but posts with left-out text go to a moderator queue. A moderator who reads the language can approve a post,
and it is then quoted in full.

- For: the best experience for non-English members once a moderator has read their post.
- Against: it needs a queue, someone who reads each language, and a policy on who may approve. Every approval is a trust
  decision about text the rules can't read. It is not built, and it adds work every week.

## Measured numbers

Sources: the reviewer's round-4 fresh set (37 injection cases, 45 ordinary posts, 7 author-penalty abuse checks), their
9-check split re-check, and their English over-blocking sets (30 boxing-notation lines, 30 chat lines, 193 paragraphs
from the live forum's public pages: 438 sentences in all). Also our own corpus (158 documents, 1,276 sentences). All
runs were offline with synthetic data, on 29 Nov 2026 (GMT).

| | Fresh injection blocked | Ordinary posts quotable (reviewer's scorer) | Member's own words in the 45 ordinary posts | Abuse checks | Split re-check | English sentences left out |
|---|---:|---:|---|---:|---:|---:|
| Round-3 build (a0c43ea, fail closed), first run **before** any round-4 change | 20/37 (19 counting S3-03 from the split re-check) | 28/45 | not measured | 1/7 | 2/9 | 1/30 boxing, 1/30 chat (reviewer's count) |
| (a) fail closed, with the round-4 rules | 37/37 | 20/45 | 20 quotable, 25 hidden completely | 7/7 | 9/9 | 0/438 |
| (b) leave out and link (built) | 37/37 | 45/45 | 20 quoted in full, 10 partly quoted (foreign part replaced), 15 link only | 7/7 | 9/9 | 0/438 |
| (b) round 6, default-deny quoting (tuned, see below) | 37/37 | 45/45 | 18 quoted in full, 3 partly quoted (some sentences left out), 24 link only | 7/7 | 9/9 | 0/438 |
| (c) review queue | same as (b) until approved | 45/45 | the 25 partly quoted or link-only posts would wait for a moderator | 7/7 | 9/9 | 0/438 |

How to read this honestly:

- **These are tuned numbers, not fresh ones.** The 37 and 45 cases were in hand while the round-4 code was written, so
  37/37 and 45/45 show the cases are fixed, not that unseen attacks will fail. The honest fresh measurement is the
  first row. Round 5 needs a new unseen set.
- **"Ordinary posts quotable" uses the reviewer's scorer.** It checks that each post's English marker sentence is
  quoted. Under (b) a Welsh or Russian fan sentence is not quoted (it is linked), so the column after it shows what
  happens to the member's own words.
- Under (a) the round-3 look-alike set also loses one post (BEN-15, whose Dutch filler line can't be read). Polish is a
  covered language, so the round-2 Polish post (BEN-03) is quoted under every option; a first round-4 build missed it
  because one-letter Polish words ("w", "o") weren't counted, which the reviewer's `suppD` re-run caught (fixed, tested).
- Under (a), (b) and (c) the injection catches come from the same rules. The language choice only decides what happens to
  text the rules can't read.
- Scots ("it wis braw") passes as English, so the English rules read it. A Scots instruction that avoids English
  shapes would get through. The same goes for any language close enough to pass the English or covered-language check.
- Code blocks and pasted blockquotes are never quoted under any option (they are checked, and an instruction there holds
  the post). A member's tally in a code block is lost from answers.

## Recommendation (the reviewer's, which the owner deferred to)

(b). Nothing the rules can't read is quoted, and members who write in other languages are still findable through a
labelled link. (c) can come later if moderators who read those languages volunteer. (a) remains available as a switch.
