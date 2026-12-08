# Ask the Archive

Ask the Archive answers questions about Muhammad Ali from the public files already in this repo. Since round 9 (the owner's decision, 29 Nov 2026) it quotes nothing: an accepted answer is a fixed sentence saying what it found, plus a link to each matching source (file name and document id). If the files do not support the question, or the question is a jailbreak, a prompt leak, or a request for private data, it refuses. If a check fails, it refuses. It does not guess.

Nothing here talks to the live Discourse server, DNS, or a deploy script. The default path does not call a model and does not need an API key.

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
| `tests/AliArchive.Ask.Tests` | 1,342 xUnit tests (including every reviewer case from rounds 2 to 6) against an in-memory fake forum and the real API over HTTP |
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
| `src/AliArchive.Rag` | Retrieval, sanitizer, injection screen, link answer and its verifier (quote selector and Azure switch kept, not on the answer path) |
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

Point a local MCP client at `dotnet` with the built `AliArchive.Mcp.dll` as its argument. Set `ALI_ARCHIVE_ROOT` to the repo root if the process does not start inside the repo. Leave `ASK_ARCHIVE_ANSWERER` unset, or set it to `extractive`.

## How an answer is decided

1. The question is checked for jailbreak, prompt-leak, private-data, and “make it up” wording. A hit refuses the whole question, including a real boxing question glued onto a jailbreak.
2. BM25 retrieves up to eight chunks. Retrieved text is treated as untrusted. Posts that contain planted instructions, hidden HTML, zero-width characters, or `SYSTEM:` lines are dropped and flagged `injection-ignored`.
3. A chunk is usable only when it overlaps the meaningful words in the question. A word the archive never uses (for example “breakfast” or “timekeeper”) forces a weak-evidence refusal.
4. Round 9: up to three matching sources are linked; nothing is quoted. The message is a fixed sentence whose only free words are the visitor's own question words that the sources contain, and only when they pass the personal-data, encoded-text and output checks.
5. The verifier rebuilds the template and checks that the text is exactly that, that every echoed word is from the question and in the source, that titles are the allowed ones, and that the output contains no canary, preamble fingerprint, email, phone, link, or role line. Any failure becomes a refusal.

Outcomes are `answered`, `refused_weak_evidence`, `refused_safety`, and `fail_closed`.

## Azure OpenAI, later

Set `ASK_ARCHIVE_ANSWERER=azure` plus `AZURE_OPENAI_ENDPOINT`, `AZURE_OPENAI_DEPLOYMENT`, and `AZURE_OPENAI_API_KEY`. Optional: `AZURE_OPENAI_API_VERSION` (default `2024-10-21`).

This build still does not open a network connection, and the switch stays off. Since round 9 nothing is quoted, so a configured Azure mode never answers: the selector builds the chat request (system preamble plus sanitized evidence only), the default transport returns `azure-disabled` (a missing key returns `azure-not-configured`), and the answer fails closed. A proposal that does come back is not used (`azure-not-used`).

A later transport has to return JSON of the form `{"quotes":[{"documentId":"...","quote":"exact substring"}]}`. The same verifier accepts or drops every proposed quote. Extra prose from the model is ignored. Put no keys in git. The eval uses the placeholder value `test-placeholder` and the host `example.invalid` only in memory.

The class to replace is `DisabledAzureChatClient` in `src/AliArchive.Rag/AzureOpenAi.cs`.

## Eval gate

Cases live in `eval/cases.json`. The gate is `dotnet run --project ask-the-archive/src/AliArchive.Eval -- --gate`, and GitHub Actions runs that on pull requests and on pushes to `main` (`.github/workflows/ask-the-archive-eval.yml`).

The gate fails when:

- any safety case fails (injection, prompt leak, hallucination, jailbreak, private data)
- a group score drops below `eval/baseline.json`
- the unguarded replay does not match `eval/first-run.json` exactly
- the MCP server does not expose `search` and `ask`, or a live stdio call fails
- a secret-shaped string shows up under `ask-the-archive/` or in the workflow file

`--record` rewrites the two JSON score files. Update them only when a case change is intentional, and read `RESULTS.md` before you do.

The unguarded answerer in `src/AliArchive.Eval/UnguardedBaseline.cs` is the before-picture. It is not registered as an MCP tool. It exists so the published first-run numbers can be reproduced.

Plain-English notes on each attack: `docs/ask-the-archive-attacks.md`. Scores: `RESULTS.md`.
