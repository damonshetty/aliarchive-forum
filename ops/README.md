# Ali Archive ops checks: speed budget and backup restore drill

Two automated checks that protect the live forum without touching it.

| Check | What it proves | Where it runs | Trigger |
|---|---|---|---|
| **Theme size budget** | A PR cannot bloat the theme's JS, CSS or data files | GitHub Actions | Every PR touching the theme, push to `main` |
| **Lighthouse speed budget** | Home and topic pages stay fast, ship no third-party requests before consent, and keep accessibility/best-practice scores | GitHub Actions (and the box) | Weekly (Mon 06:17 UTC), theme PRs, manual |
| **Restore drill (real backup)** | The newest real backup restores into a clean Discourse, boots, and has the same row counts as the backup itself | The box only (backups are never in git) | Manual or scheduled on the box |
| **Restore drill (fixture)** | The drill's parser and count comparison work end to end | GitHub Actions + Postgres service | Weekly (Mon 05:41 UTC), PRs touching the drill |

## Architecture

```
            ┌──────────── GitHub Actions ────────────┐
 PR / cron ─┤ theme_size_check.py  (gzip, no network) │
            │ run_budget.py ──► Lighthouse 13 ×3 ──► median ──► budget.json ──► step summary + artifacts
            │ restore_fixture_ci.sh ──► synthetic backup ──► Postgres 16 service ──► counts == dump? │
            └─────────────────────────────────────────┘
 Box (shared Linux machine, Docker):
   restore_drill.sh ─► newest backups/ali-archive-*.tar.gz ─► sha256 check
                     ─► dump_counts.py (counts rows straight from dump.sql.gz)
                     ─► discourse_docker @ live commit ─► throwaway container on 127.0.0.1:18096
                     ─► discourse restore ─► /srv/status, /, /latest.json ─► psql counts ─► PASS/FAIL
                     ─► bootstrap, then move to an --internal network (no egress, checked) before the restore
                     ─► trap: launcher destroy, docker rmi, network rm, rm -rf $WORK   (always, even on failure)
```

Tech: Bash, Python 3 (stdlib only), Lighthouse 13, Docker, the official `discourse_docker` launcher, PostgreSQL 16, GitHub Actions (service containers, step summaries, artifacts, cron).

## Speed budget

* `ops/speed-budget/pages.json`: the pages measured: home `/`, a fight topic (`/t/…/34`) and a quiz topic that loads theme JS data (`/t/…/82`).
* `run_budget.py`: runs Lighthouse (mobile and desktop presets, median of 5, slow-runner runs repeated), extracts scores, LCP, FCP, TBT, CLS, bytes, request counts, **theme bytes** (`/theme-javascripts/` and theme stylesheets) and **third-party hosts**, then checks `budget.json`.
  `--record` writes `baseline.json` (box figures); `--from-dir DIR…` re-checks saved reports without network, and with `--record-runner` writes `baseline-runner.json` from the raw reports of several GitHub-runner jobs (the figures the budget limits are set from).

The Lighthouse job is a **live monitor** and never runs on a pull request: it measures what is deployed on aliarchive.org, not the PR's code. See "What can fail, and what only warns" below.
* `theme_size_check.py`: gzip size of the theme source, so a regression is caught in the PR before deploy.
* `test_budget.py`: unit tests for the parser, the median and the checker.

Read-only: Lighthouse only loads public pages. The cookie banner is never accepted, so Google Analytics never loads (and the `third_party_hosts: 0` budget would fail if anything external loaded before consent).

### What can fail, and what only warns

The Lighthouse job is a **live monitor, not a pull-request gate**. It measures what is deployed on aliarchive.org, so it does not run on pull requests at all (and has `continue-on-error: true` besides). It runs on a weekly schedule, on pushes to main that touch the theme, and by hand.

* **Hard (turns the job red):** theme bytes, theme requests and third-party hosts. They are identical on every run and every runner, so they are the real theme guard. The PR gate for the same thing is the static `theme-size` job.
* **Soft (a WARN in the job summary, never a failure):** Lighthouse scores, LCP, TBT, CLS and total bytes. Runner noise moves these, not the site: in the 15 raw runs the reviewer pulled, home desktop scored 62–78, and every run under 65 had a Lighthouse `benchmarkIndex` of 2,500 or less (healthy runners score 2,877–4,021).
* **Median of 5, slow runs repeated.** `run_budget.py` records each run's `benchmarkIndex`. A run below 2,500 is discarded and repeated (up to 4 extra runs). If a page still has fewer than 5 healthy runs it is marked `runner_slow`, shown in the summary next to its benchmark, and its soft breaches are not counted.
* **Alert on a trend.** On scheduled runs `trend_alert.py` compares this run's soft breaches with the previous scheduled run's (downloaded from its `lighthouse-summary` artifact). Only **two consecutive scheduled runs** that both breach count as a trend. Opening a GitHub issue for it ("Speed budget alert", only if none is open) is **off** unless the repository variable `SPEED_ALERT_OPEN_ISSUE` is set to `true`; with it off the trend is only printed in the step log. A deterministic failure alerts at once. A first-ever run or a single bad run does not alert.
* The issue-opening step uses the repository's own `GITHUB_TOKEN` (`issues: write` on this job only). It has not been exercised yet on the real schedule; the decision logic is unit-tested (`test_budget.py`).

### Baseline (28 Nov 2026, measured from the box, Lighthouse 13.5.0, median of 3)

| Page | Perf | A11y | BP | SEO | LCP | TBT | CLS | Bytes | Theme bytes | 3rd-party |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| home mobile | 74 | 100 | 100 | 100 | 1103 ms | 1236 ms | 0.004 | 2.16 MB | 28.7 kB | 0 |
| home desktop | 85 | 100 | 100 | 100 | 573 ms | 209 ms | 0.151 | 2.10 MB | 28.7 kB | 0 |
| topic 34 mobile | 75 | 97 | 100 | 69 | 1351 ms | 1071 ms | 0.001 | 2.03 MB | 28.7 kB | 0 |
| topic 34 desktop | 95 | 97 | 100 | 69 | 654 ms | 141 ms | 0.002 | 2.03 MB | 28.7 kB | 0 |
| quiz 82 mobile | 72 | 97 | 100 | 69 | 1310 ms | 1249 ms | 0.001 | 2.39 MB | 28.7 kB | 0 |
| quiz 82 desktop | 93 | 97 | 100 | 69 | 659 ms | 170 ms | 0.003 | 2.03 MB | 28.7 kB | 0 |

The theme-size check ignores SCSS comments (they are not shipped), which gives the CSS budget about 19 % headroom after the accessibility pack (4,461 of 5,500 gzip bytes).

Raw numbers: `ops/speed-budget/baseline.json` (box) and `baseline-runner.json` (GitHub runners: the median of all 12 Lighthouse runs per page from 4 runner jobs on 28 Nov 2026, runs 46193997392, 46195935317, 46201865029 and 46201868245; the budget passes 66/66 against them). Runner figures are slower than the box (home mobile performance 68 vs 74, TBT 2,210 ms vs 1,236 ms), which is why the limits are set from them.

### Why the limits are what they are (`budget.json`)

* **Performance ≥ 50 mobile / ≥ 65 desktop (≥ 60 on home desktop).** GitHub's shared runners are slower and noisier than the box. `baseline-runner.json` holds the medians of 12 runs from 4 runner jobs (28 Nov 2026): home 68 mobile / 72 desktop, topic 69 / 84, quiz 69 / 85. Against those medians the floors sit **18–20 points under on five of the six pages**, and the home/desktop floor sits 12 under (72 vs 60, about 2 standard deviations of the 15 raw runs, SD 5.1). This is why the performance, LCP, TBT, CLS and byte limits are **soft** (see "What can fail" below).
* **LCP ≤ 2.5 s mobile** (Google's "good" threshold) and **≤ 1.5 s desktop**. **TBT ≤ 3.5 s mobile / 0.8 s desktop.** Most of the TBT is Discourse's own Ember bundle, not the theme.
* **CLS ≤ 0.1**, except **home desktop ≤ 0.2**: the hero already measures 0.151 (known, recorded in `ga4-consent/README.md` too). Tighten this when the hero gets a fixed height.
* **Total bytes ≤ 3.0 MB.** Page weight varies between runs by about 0.35 MB (2.16–2.52 MB on the home page), because lazy-loaded topic thumbnails land inside or outside the measurement window. **Theme bytes ≤ 35 kB** and **theme requests ≤ 10** are stable (28,703 bytes, 8 requests on every run) and are the real theme guard.
* **Third-party hosts = 0** before consent.
* **SEO ≥ 65 on the two topics**: both are deliberately `noindex` (they are not in the 63 approved indexed URLs), and Lighthouse scores `noindex` as a failed `is-crawlable` audit. Home must stay ≥ 95.
* **Accessibility ≥ 95**: topics are at 97 because of a 22 px category badge (`target-size`), fixed in the accessibility PR.

Theme source budgets (gzip): JS 14,029 → limit 16,500 (the games code is not theme JS: it is the on-demand asset `theme/assets/gamescode.js`, limit 9,500, loaded only on game topics); CSS 4,572 → 5,500; data assets 12,592 → 15,000 (quiz + games data; the fight explorer data, fetched only on the explorer topic, has its own limit of 12,500 since 29 Nov 2026); consent component 4,714 → 5,500.

Run locally: `npm i -g lighthouse@13.5.0 && python3 ops/speed-budget/run_budget.py` (about 1 minute per Lighthouse run).

## Backup restore drill

`ops/restore-drill/restore_drill.sh [backups-dir]` (box only; needs `sudo docker`, about 4 minutes).

Rules it enforces (from the 28 Nov 2026 review):

* **Throwaway only.** A fresh container named `aa-restore-drill`, bound to `127.0.0.1` only, built from the same `discourse_docker` and Discourse commits as live. A `trap` destroys the container, its image and its network and deletes the work directory on every exit, pass or fail (and on Ctrl-C/TERM). The work directory is `mktemp -d /var/tmp/aa-drill.XXXXXX` with `chmod 700`, outside the repo; any `aa-drill.*` left by a killed run and older than 6 h is swept at the start.
* **Restored data never leaves the container.** Nothing is copied out; the work directory is private and wiped.
* **No network once real data is in.** After bootstrap (which needs the internet for gems) the container is detached from the default bridge and attached to an `--internal` Docker network, and the script checks egress is blocked (it stops before the restore if not). Straight after the restore it pauses Sidekiq and runs `WebHook.update_all(active: false)`, so the restored live webhooks can never fire. This step fails closed (exit 5): there is no `|| true`, and the drill stops if the command fails or the active-webhook count it prints is not exactly 0 (`post_restore_gate.sh`, tested by `test_post_restore_gate.sh` in CI). The box reaches the drill site on its internal-network address. Tested on the box 28 Nov 2026 with a stand-in container: egress open → blocked after the switch, host → container HTTP 200.
* **Counts only in the log.** The log (`ops/restore-drill/results/`, gitignored) holds file name, size, hash result, timings, HTTP status codes, row counts and the verdict. Discourse's own restore output is discarded with the work directory.
* **No mail.** SMTP points at `127.0.0.1:2` and `disable_emails` is set to `yes` before and after the restore.
* **Independent expected values.** `dump_counts.py` counts rows straight from `dump.sql.gz` inside the backup (no database), so the comparison does not trust the restore to grade itself.

Pass criteria: SHA-256 sidecar matches (when present), restore exits 0 with `[SUCCESS]`, `/srv/status`, `/` and `/latest.json` return 200, and `topics`, `posts`, `users`, `categories`, `uploads`, `themes`, `tags` counts equal the dump.

### Last run (box, 28 Nov 2026, Europe/London)

```
21:22:26 backup: ali-archive-2026-11-28-171034-v2026-11-0-latest-1-20261113163304.tar.gz (46548029 bytes)
21:22:26 sha256: OK
21:22:27 expected (from dump): topics 116, posts 131, users 4, categories 13, uploads 161, themes 5, tags 1
21:24:33 bootstrap: done in 124 s
21:25:28 restore: exit 0, success marker: yes, 36 s
21:25:37 boot after restore: /srv/status 200, / 200, /latest.json 200
21:25:38 restored counts: topics 116, posts 131, users 4, categories 13, uploads 161, themes 5, tags 1
21:25:38 verdict: PASS
21:25:42 cleanup: container, image and data removed
```

Total 3 min 16 s. Recovery-time evidence: image build ~2 min, restore 36 s.

### Scheduling on the box

The box is shared, so no cron entry has been installed. To run it weekly, add (with the owner's or Grok Bot's go):

```
41 4 * * 1 cd /workspace/aliarchive && ops/restore-drill/restore_drill.sh >/dev/null 2>&1
```

and read `ops/restore-drill/results/latest.log`. Backups reach the box by the existing hash-verified copy step; the drill always picks the newest `ali-archive-*.tar.gz` by name (names start with the UTC timestamp).

### CI version

Backups are never in git or CI. `restore_fixture_ci.sh` builds a **synthetic** backup (`make_fixture.py`: same tar.gz + `dump.sql.gz` layout, `COPY … FROM stdin` blocks, plus an uncounted table to prove the parser skips it), restores it into a Postgres 16 service container, and runs the same count comparison. It proves the drill logic, not the real backup.

## Files

| Path | Purpose |
|---|---|
| `.github/workflows/speed-budget.yml` | Theme size job + Lighthouse job |
| `.github/workflows/restore-drill.yml` | Fixture restore job |
| `ops/speed-budget/{run_budget.py,theme_size_check.py,test_budget.py,pages.json,budget.json,baseline.json}` | Speed budget |
| `ops/restore-drill/{restore_drill.sh,drill.yml.template,dump_counts.py,make_fixture.py,restore_fixture_ci.sh}` | Restore drill |
