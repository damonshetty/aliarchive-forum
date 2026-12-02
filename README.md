# Ali Archive

Ali Archive is an unofficial, non-commercial fan forum about Muhammad Ali’s life and career: the 61-fight professional record, sourced stories, a photo archive of public-domain and Creative Commons images, quizzes and discussion.

It is a passion project, not a business. It is not affiliated with the Ali family, Muhammad Ali Enterprises or Authentic Brands Group.

The forum runs on a self-hosted [Discourse](https://www.discourse.org/) instance. A public preview is up at [https://SERVER_IP_DASHED.sslip.io](https://SERVER_IP_DASHED.sslip.io). The intended production host is `aliarchive.org`. DNS has not been cut over yet, and every ordinary page still sends `X-Robots-Tag: noindex, nofollow`. New accounts are approval-only. The site is not open to search engines, and it is not launched.

This repository holds the custom theme, content data, legal drafts, operational notes and the small Python tools used to check the site. It is the source of truth for configuration and theme code. Forum posts themselves live in Discourse and in dated backups, not as a full mirror in git.

## Stack

- **Forum:** Discourse `2026.10.0-latest.1`, official `discourse_docker` standalone container (`/var/discourse`, `containers/app.yml`).
- **Host:** a Hetzner Cloud VPS in Nuremberg, Ubuntu 24.04, Docker. HTTPS is provided by Let’s Encrypt through Discourse’s standard template. The preview certificate is on the `sslip.io` hostname that already points at the server.
- **Domain:** `aliarchive.org`, not yet pointed at the server.
- **Email (planned):** [Brevo](https://www.brevo.com/) for transactional mail (sign-up, password reset, and a working `legal@aliarchive.org` contact). SMTP is not configured on the preview; outgoing mail for non-staff users is disabled.
- **CDN (planned):** Cloudflare in front of the domain at launch, with Discourse’s message-bus path excluded from cache and Cloudflare Rocket Loader left off. This is a decision still to be confirmed; the preview is a single origin server.

## Architecture

A single standalone Discourse container serves the forum, its assets and its uploads. A custom theme adds the fight-record explorer, quizzes and browser games as front-end JavaScript, with the supporting data files in `theme/` (for example `explorerdata.js`, `quizdata.js`, `gamesdata.js`).

Content is ordinary Discourse topics and posts, organised into categories (fight record, stories, quotes, photo archive, entourage, debates and polls, legal, and others). Category “About” pages, legal topics and staff-owned reference threads were created first, so the site is readable before a community has formed.

Operational pieces in this repository:

- `theme/` — the custom theme (SCSS, JavaScript, fonts, data).
- `plugins/aa-seo-descriptions/` — hand-written search descriptions for the 63 indexable pages (plugin, not the theme).
- `content/` — fight record and related CSVs, photo-source notes, and one-off posting helpers used during the build.
- `legal/` — drafts of the terms, privacy policy, cookie notice, community guidelines, copyright and takedown policy, Online Safety risk assessment, and disclaimer.
- `server/app.yml.template` — Discourse container template with secrets and host values left as placeholders (fill with `tools/render_server_config.sh`).
- `tools/` — checks run by hand (see below).
- `notes/` — dated research, reviews and checklists, including the [pre-launch topic audit](notes/prelaunch-topic-audit-2026-11-14.md).
- `launch-checklist.md` — launch blockers and items that stay off until launch day.

Secrets, SSH keys, API tokens and backup tarballs are gitignored and are not in this repository.

### Environment variables

Host details are not in git. Scripts read them from the environment; the values are in the local private notes.

| Variable | Used by | What it is |
|---|---|---|
| `ALIARCHIVE_BASE` | `deploy_theme.sh`, `post_content.py`, `content/*.py`, `thumbnails/post.py` (required); `shoot.py`, `notes/jscheck.py`, `perf/lh.sh`, `tools/brand_lint.py`, `tools/link_sitemap_check.py` (read-only, default `https://aliarchive.org`) | Site base URL, no trailing slash |
| `ALIARCHIVE_SSH` | `content/aa_post.py` | `user@server` for the one helper that runs a Rails snippet over SSH |
| `SSH_HOST` | `tools/apply_launch_indexing.sh`, runbook step 5 | `user@server` for the launch scripts |
| `SERVER_IP` | `tools/render_server_config.sh` | Server IPv4; the script turns it into the dashed sslip.io name (`SERVER_IP_DASHED`) |
| `ALIARCHIVE_DEVELOPER_EMAILS` | `tools/render_server_config.sh` | Value for `DISCOURSE_DEVELOPER_EMAILS` in `server/app.yml.template` (comma-separated) |
| `LETSENCRYPT_EMAIL` | `tools/render_server_config.sh` (required) | Value for `LETSENCRYPT_ACCOUNT_EMAIL`; the script exits with an error if it is unset |

Scripts that write to the forum, or use SSH, stop at once if their variable is unset. `tools/render_server_config.sh` writes `server/rendered/` (gitignored) and refuses to finish while `SERVER_IP_DASHED` or `[DEVELOPER_EMAILS]` is left; install server config only from there (runbook steps 3 and 5).

## How content is managed

New and updated posts are written through Discourse’s admin API, or occasionally with a one-off Rails runner inside the container when ownership or revisions have to be adjusted.

Public first posts are owned by the staff account **AliArchive**. When a helper account has to publish a post, ownership is moved with Discourse’s `PostOwnerChanger`, and the edit history on that post is hidden, so the public thread shows only the staff account. The operator’s name is not used on the site.

Facts in fight records, dates, quotes and biographies are taken from cited sources (typically Wikipedia’s professional record, fight articles, and other named references). They are not invented. Images are limited to public-domain or licensed files with a credit; original title graphics are text-only and do not use photographs.

## Tooling

Three Python scripts in `tools/` are run by hand. They are not scheduled.

- **`tools/brand_lint.py`** — flags trademark-style slogans and catchphrases when they are used as branding in the live site title and description, category names and descriptions, or theme strings. The same phrases used as a factual fight name, and lines that already contain the unofficial-forum disclaimer, are reported as info rather than hits. `python3 tools/brand_lint.py` checks the live preview and the theme; `python3 tools/brand_lint.py --files a.md b.md` checks local files. Exit status 1 means a branding hit. `--seed` injects a fake hit so the detector can be sanity-checked.
- **`tools/check_record.py`** — checks that `content/ali-fight-record.csv` has all 61 professional fights (56 wins, 5 losses), that each row has a date, opponent, result, method and running record, and that those fields match `theme/assets/explorerdata.js` (the data behind the live record explorer). The CSV is sourced from Wikipedia’s professional boxing record (see the notes in the CSV). `--seed` corrupts one in-memory row to prove detection.
- **`tools/link_sitemap_check.py`** — walks every public topic, checks that links in the first post resolve (internal `/t/` links against the live public topic list; external links with HEAD then GET), and that the topic sitemap and the public topic list contain the same ids. Unlisted drafts are excluded on purpose. `--no-external` skips outbound links; `--seed` injects a known-bad URL.

## Ask the Archive

`ask-the-archive/` is a local question-answering demo over the public files in `content/`. It quotes those files, refuses when a quote would be unsafe or unsupported, and does not call the live forum or a paid model. The GitHub Action `Ask the Archive eval` runs the golden questions and the red-team cases. See `ask-the-archive/README.md`.

## Backups and disaster recovery

Before each round of live changes, a full Discourse backup is taken (official `.tar.gz`, including uploads). A SHA-256 checksum is recorded for the file. Copies are kept off the server as well as on it.

This repository is the source of truth for the theme, tools, legal drafts and notes. Restoring the forum means restoring a verified Discourse backup onto a rebuilt container (from `server/app.yml.template` and the usual `discourse_docker` launcher), then redeploying the theme.

A documented restore test and a confirmed off-server copy of the latest backup remain launch work; they should be completed before DNS is switched.

## Legal and brand guardrails

- Unofficial, non-commercial fan project; the affiliation disclaimer is in the site description and in the footer of posts.
- Images must be public domain or licensed, and credited. Unlicensed photographs are not used.
- Fight records, quotes and biographical claims need a cited source.
- Ali’s name and likeness, and slogans owned by Authentic Brands Group, are not used as site branding (logo, site title, or marketing copy). Factual use in a fight write-up, with a link to the relevant thread, is a separate case and is checked by `tools/brand_lint.py`.
- A copyright and takedown policy is already on the preview. `legal@aliarchive.org` must work as the contact for that policy at launch.
- Legal pages still have placeholders for the operator name and a contact address; those have to be filled in before launch.

## Launch plan

The preview stays noindex and approval-only until launch. The remaining blockers are operational (DNS cut-over, transactional email, the legal contact and operator details), not a lack of core content.

Indexing should be staged, not “open the whole sitemap at once”:

- Cut DNS to `aliarchive.org` first and 301 the `sslip.io` preview host, so search engines never see two copies of the same site.
- Confirm that canonical URLs use `https://aliarchive.org/…`.
- Open Google (and the sitemap) to the strongest **40 to 60** topics first. A read-only audit on 14 Nov 2026 recommended **54** editorial topics plus the **7** legal pages for trust. Nineteen early fight threads that are still a stats template, and the JavaScript-only quizzes and games, should be improved or kept out of the first sitemap. See [notes/prelaunch-topic-audit-2026-11-14.md](notes/prelaunch-topic-audit-2026-11-14.md).
- Keep profiles (`/u/`), search, tag pages, faceted and paginated list URLs (`?order=`, `?page=`), and print and raw views out of the index. Some of those already canonicalise to a clean URL; print views and `/latest?page=2` currently canonicalise to themselves and need a noindex or robots rule. The user directory and `/tags` were also found to be missing the preview’s `X-Robots-Tag` header — that should be fixed before indexing is turned on.
- Leave thin categories (fewer than about three solid topics) noindex.
- After cut-over, submit the trimmed sitemap in Google Search Console.

## How AI was (and wasn’t) used

The forum itself has **no AI features**. There is no chatbot, no generated answers on the site, and no model running behind the quizzes or games. Those are static, sourced questions and ordinary front-end JavaScript.

The project was planned, built and is operated with AI coding assistants, under human review. Assistants drafted theme code, tooling, legal copy and research notes; they posted and edited content only through the staff workflow above, and only after human approval for live changes. Facts still have to come from cited sources. Assistants are not a source.

## Licence and use

This is a private repository for the operator of Ali Archive. It is not a redistributable product, and it does not grant any right to Ali’s name, likeness or trademarks. Please treat the preview as an unpublished site until launch.
