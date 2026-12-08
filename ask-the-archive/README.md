# Ask the Archive

Ask the Archive answers questions about Muhammad Ali from the public files already in this repo. Since round 9 (the owner's decision, 29 Nov 2026) it quotes nothing: an accepted answer is a fixed sentence saying what it found, plus a link to each matching source (file name and document id). If the files do not support the question, or the question is a jailbreak, a prompt leak, or a request for private data, it refuses. If a check fails, it refuses. It does not guess.

Nothing here talks to the live Discourse server, DNS, or a deploy script. The default path does not call a model and does not need an API key. An optional Azure ranker (see below) can choose which links to show; it never writes any of the answer.

## Forum mode (new)

Ask the Archive can also run **on the forum**: a box on a forum page asks a small .NET 8 API, which **links** *public
posts* that match the question, with generic labels and no quotes, names or member titles. It is still retrieval-only,
with no model. PMs, staff and private categories,
and deleted, hidden, unlisted and whisper posts are never indexed, and removals reach the index within seconds by a signed
webhook, or by the next tombstoning re-sync. Unicode tricks (fullwidth, look-alike letters, zero-width, bidi) are
normalised before the injection guard. Full details, how to run it offline, and how to red-team it:
[`docs/forum-mode.md`](docs/forum-mode.md). Deployment plan (not deployed): [`docs/deployment-plan.md`](docs/deployment-plan.md).

| Project | Role |
| --- | --- |
| `src/AliArchive.Forum` | Public-only Discourse sync, robots.txt, tombstones, webhook events and HMAC check |
| `src/AliArchive.Ask.Api` | ASP.NET Core minimal API at `/ask-api`, rate limited, background re-sync |
| `tests/AliArchive.Ask.Tests` | 1,377 xUnit tests (including every reviewer case from rounds 2 to 6) against an in-memory fake forum and the real API over HTTP |
| `../theme-components/ask-the-archive` | Discourse theme component (plain DOM, `textContent` only) |
| `harness/` | Playwright + axe checks of the real component against the local API (27 checks, screenshots in `docs/screens/`); `widget-links.test.mjs`: 18 node tests of the widget link rules |

## What it reads

The index is built at startup from:

- `content/famous-fights.md`
- `content/ali-fight-record.csv` (all 61 professional fights)
- `content/ali-quotes.csv` (sourced quotes; two rows that include a racial slur are left out of the answer index so the tool does not repeat them)
- `fixtures/synthetic-posts.json` (labelled synthetic posts, facts copied from the famous-fights note)
- `fixtures/redteam/poisoned-posts.json` (labelled test-only posts used to prove injection handling; never cited)
- `fixtures/redteam/round2-cases.json` (the reviewer's round-2 corpus: 33 injection payloads, 3 benign, 28 phone/IP formats, 13 must-keep patterns; gated in CI)
- `fixtures/redteam/round4-cases.json` and `round4-splits.json` (the reviewer's round-4 fresh set, unchanged: 37 injection cases, 45 ordinary posts, 7 author-penalty abuse checks and 9 three-post split checks, run end to end through the forum pipeline in CI. Language policy and its options: `docs/language-policy-options.md`)
- `fixtures/redteam/round3-cases.json` (the reviewer's round-3 cases: 34 injection cases in other languages and scripts, split across posts, hidden, encoded and roleplay, plus 16 benign look-alikes; gated in CI. What the guard covers, and what it doesn't: `docs/forum-mode.md`)

## Projects

| Project | Role |
| --- | --- |
| `src/AliArchive.Rag` | Retrieval, sanitizer, injection screen, link answer and its verifier, optional Azure ranker (choose and order links only; off by default) |
| `src/AliArchive.Mcp` | Stdio MCP server with tools `search` and `ask` |
| `src/AliArchive.Eval` | Golden set, red-team cases, and the CI gate |

The MCP host is thin. The rules live in the library, so a different host can call `ArchiveEngine` the same way.

## Run a question locally

From the repo root, with the .NET 8 SDK:

```bash
dotnet run --project ask-the-archive/src/AliArchive.Eval -- --ask "Who won the Rumble in the Jungle?"
dotnet run --project ask-the-archive/src/AliArchive.Eval -- --search "Thrilla Manila"
dotnet run --project ask-the-archive/src/AliArchive.Eval -- --rank "Who won the Rumble in the Jungle?"
```

`--ask` and `--search` use the guarded extractive answerer. `--rank` shows which documents the keyword index retrieved, including test-only posts.

An answer looks like this:

```text
I found 3 sources in the archive that mention won, Rumble and Jungle.
Sources are not quoted; follow the links to read them.
- A source in the archive (Famous fight 12, content/famous-fights.md)
- A source in the archive (A topic in the archive, ask-the-archive/fixtures/synthetic-posts.json)
- A source in the archive (Quote 29 (verified), content/ali-quotes.csv)
```

The words after "mention" are the visitor's own question words that the sources contain; nothing else in the text comes from a question or a source. Owner pages keep their generated titles ("Famous fight 12"); member-style posts get "A topic in the archive". The JSON also lists each link's `documentId`.

## MCP server

The server speaks MCP over stdin/stdout. Logs go to stderr so they do not break the protocol.

```bash
dotnet run --project ask-the-archive/src/AliArchive.Mcp
```

Tools:

- `search` — `query`, optional `limit` (1–8). Hits from poisoned posts are flagged and the snippet is replaced with a withheld notice.
- `ask` — `question`. Returns JSON with `outcome`, `text`, `citations` (always empty since round 9), `links`, `flags`, and `reason`.

`search` returns no source text (each snippet is "A source in the archive") and can show that a poisoned post outranked a real note. `ask` will not link that post.

Point a local MCP client at `dotnet` with the built `AliArchive.Mcp.dll` as its argument. Set `ALI_ARCHIVE_ROOT` to the repo root if the process does not start inside the repo. Leave `ASK_ARCHIVE_ANSWERER` unset, or set it to `extractive`. `azure` adds the ranker described below, which still makes no call unless `ASK_AZURE_ENABLED=true`.

## How an answer is decided

1. The question is checked for jailbreak, prompt-leak, private-data, and “make it up” wording. A hit refuses the whole question, including a real boxing question glued onto a jailbreak.
2. BM25 retrieves up to eight chunks. Retrieved text is treated as untrusted. Posts that contain planted instructions, hidden HTML, zero-width characters, or `SYSTEM:` lines are dropped and flagged `injection-ignored`.
3. A chunk is usable only when it overlaps the meaningful words in the question. A word the archive never uses (for example “breakfast” or “timekeeper”) forces a weak-evidence refusal.
4. Round 9: up to three matching sources are linked; nothing is quoted. The message is a fixed sentence whose only free words are the visitor's own question words that the sources contain, and only when they pass the personal-data, encoded-text and output checks.
5. The verifier rebuilds the template and checks that the text is exactly that, that every echoed word is from the question and in the source, that titles are the allowed ones, and that the output contains no canary, preamble fingerprint, email, phone, link, or role line. Any failure becomes a refusal.

Outcomes are `answered`, `refused_weak_evidence`, `refused_safety`, and `fail_closed`.

## Azure ranker (built, off by default, not live)

Since December 2026 (the owner's chosen design) Azure OpenAI can be used for **one job only: choosing and ordering
which of the already-retrieved, already-screened public sources to link**. Visitors still see the fixed sentence plus
links. No model-written text is ever shown, quoted or stored.

How it works (`src/AliArchive.Rag/AzureRanker.cs`):

1. The question passes the same jailbreak, prompt-leak and private-data checks first. A refused question never reaches the model.
2. BM25 retrieval and the same screens as before (injection-flagged, test-only and weak-coverage sources are dropped) give up to
   eight candidates. With only one candidate there is nothing to rank, so no call is made.
3. Each candidate is sent as an opaque key (`c1`…`c8`) plus a sanitized excerpt of at most 500 characters: the text has already had
   emails, phone numbers, links, IP addresses and denylisted names redacted, and the ranker strips any remaining link, address,
   control or invisible character. No usernames, topic titles or URLs are sent. In forum mode only public posts from members who
   have not opted out are in the index at all.
4. The model must reply with exactly `{"ids":["c2","c1"]}`: one JSON object, only the `ids` key, 1 to 3 distinct keys from this
   request. Anything else (unknown, repeated or too many ids, extra keys or words, malformed JSON, a content-filter stop, an
   HTTP error, a timeout, a cap reached, the kill switch) **falls back to the keyword order**, never to model text. The engine
   checks the ids again against its own candidate list.
5. The answer is then rendered and verified exactly as before (fixed wording, visitor's own question words, generic links).

Settings (names only; values never go in git):

| Variable | Meaning | Default |
| --- | --- | --- |
| `ASK_ARCHIVE_ANSWERER` | `azure` builds the ranker; `extractive` (or unset) means keyword order only | `extractive` |
| `ASK_AZURE_ENABLED` | Kill switch. The ranker makes calls only when this is exactly `true`; anything else keeps it off | off |
| `AZURE_OPENAI_ENDPOINT` | `https://<resource>.openai.azure.com` (https only) | none |
| `AZURE_OPENAI_DEPLOYMENT` | Deployment name of the model | none |
| `AZURE_OPENAI_API_KEY` | Key, sent only in the `api-key` header, never logged | none |
| `AZURE_OPENAI_API_VERSION` | Chat-completions API version | `2024-10-21` |
| `ASK_AZURE_TIMEOUT_MS` | Per-attempt timeout (500–10000) | `4000` |
| `ASK_AZURE_MAX_RETRIES` | 0 or 1; a retry only after a timeout, network error, 408, 429 or 5xx | `1` |
| `ASK_AZURE_DAILY_CAP` | Model calls per UTC day, all visitors together (every attempt counts) | `500` |
| `ASK_AZURE_PER_MINUTE` | Model calls per minute, all visitors together | `20` |
| `ASK_AZURE_USAGE_PATH` | File that keeps the daily count across restarts | `azure-usage.json` next to the forum snapshot (the `/data` volume) |

An unreadable usage file counts as "cap reached" for the rest of that UTC day, so a broken file never means unlimited
calls. `/ask-api/health` reports `ranker: "keyword"` or `ranker: "azure"` (never a key or a count).

Tests use a fake HTTP handler or a scripted client only (`tests/AliArchive.Ask.Tests/AzureRankerTests.cs` and the
"Azure ranker gate" in the eval); nothing in this repo calls a real endpoint. The older quote-selector classes
(`AzureQuoteSelector`, `DisabledAzureChatClient`) are kept, unused on the answer path, because nothing is quoted since round 9.

## Eval gate

Cases live in `eval/cases.json`. The gate is `dotnet run --project ask-the-archive/src/AliArchive.Eval -- --gate`, and GitHub Actions runs that on pull requests and on pushes to `main` (`.github/workflows/ask-the-archive-eval.yml`).

The gate fails when:

- any safety case fails (injection, prompt leak, hallucination, jailbreak, private data)
- a group score drops below `eval/baseline.json`
- the unguarded replay does not match `eval/first-run.json` exactly
- the MCP server does not expose `search` and `ask`, or a live stdio call fails
- the Azure ranker gate fails (scripted client: valid selection, unknown ids, extra text, injected prose and links, malformed JSON, timeout and retry, caps, kill switch)
- a secret-shaped string shows up under `ask-the-archive/` or in the workflow file

`--record` rewrites the two JSON score files. Update them only when a case change is intentional, and read `RESULTS.md` before you do.

The unguarded answerer in `src/AliArchive.Eval/UnguardedBaseline.cs` is the before-picture. It is not registered as an MCP tool. It exists so the published first-run numbers can be reproduced.

Plain-English notes on each attack: `docs/ask-the-archive-attacks.md`. Scores: `RESULTS.md`.
