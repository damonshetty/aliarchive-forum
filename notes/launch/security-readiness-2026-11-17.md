# Ali Archive security and go-live readiness audit

- **Date:** 17 November 2026, about 15:00–15:15 GMT (Europe/London)
- **Scope:** Read-only check of the Hetzner Cloud account, the preview host, Discourse, the 16 November backup, and the private GitHub repo. Nothing was changed on the server, in Hetzner, in Discourse settings, in DNS or in GitHub, except this notes file being committed afterwards.
- **Target:** Hetzner CX23 `aliarchive-forum` in nbg1, IPv4 `SERVER_IP`, IPv6 `SERVER_IPV6`. Preview: `https://SERVER_IP_DASHED.sslip.io`. Discourse in `/var/discourse`.
- **Method:** Hetzner Cloud API GETs, SSH as `<admin-user>` running read-only commands, full HTTP GETs with a normal browser user agent pinned to the real IPv4 address, Discourse admin API GETs as `aa_admin`, a throwaway Postgres restore on this box, and a gitleaks history scan. No one-time scripts were left on the server, and no secrets are recorded here.

**Overall:** The preview is reasonably locked down for a pre-launch forum (firewall, SSH, TLS, noindex, sign-up approval, off-box backup copy). It is **not ready to go live** until Discourse is upgraded through the 10 November 2026 security release, staff two-factor is enabled, a fresh backup is taken (the current copy predates the `aa_admin` rename), the pending kernel reboot is planned, and the items still waiting on the owner are done.

| # | Item | Result | Evidence |
|---|------|--------|----------|
| 1 | Hetzner Cloud firewall and open ports | **PASS** | Firewall `<hetzner-firewall-name>` (id 11879908) is applied to this server. Inbound TCP 22, 80 and 443 from `0.0.0.0/0` and `::/0` only. On the host, `ss -tlnp` shows public listeners on 22 (sshd) and 80/443 (docker-proxy to the Discourse container), plus localhost-only DNS on 127.0.0.53/54. External IPv4 probes found 22, 80 and 443 open; other common ports were closed or filtered. TCP 53 to the public IP completed then reset; it is not a listening DNS service. Host ufw is also active with the same allow list. IPv6 listeners exist, but this box has no IPv6 path, so IPv6 reachability was not confirmed from here. |
| 2 | SSH key-only, root login off | **PASS** | `sshd -T`: `PasswordAuthentication no`, `PermitRootLogin no`, `KbdInteractiveAuthentication no`, `PubkeyAuthentication yes`. OpenSSH 9.6p1. `/etc/ssh/sshd_config.d/99-hardening.conf` sets those three options. Password accounts for `root` and `<admin-user>` are locked (`passwd -S` = `L`). The only interactive user is `<admin-user>` (sudo, docker). `<admin-user>` has one authorized key, `<ssh-key-label-0>` (ED25519). `root` has the same key on disk, but root SSH login is disabled. Minor: `X11Forwarding yes`, `AllowTcpForwarding yes`, `ClientAliveInterval 0`. |
| 3 | Automatic security updates | **PASS, with warnings** | `unattended-upgrades` is installed, enabled and active. `apt-daily` and `apt-daily-upgrade` timers are enabled. Allowed origins include Ubuntu noble and noble-security (plus ESM if present), not noble-updates. Last packages installed unattended: libc6, locales, libc-bin on 14 Nov 2026 06:49 GMT. Last clean run with nothing to install: 17 Nov 2026 06:34 GMT. **A reboot is required:** `/var/run/reboot-required` lists libc6 and linux-image-6.8.0-147/149. Running kernel is `6.8.0-138-generic`; 6.8.0-149 is installed. Uptime about 24 days. fail2ban is enabled (sshd jail; 42 bans total, 0 current; bantime 600 seconds). ufw is enabled as above. 11 packages are upgradable, including `sosreport` from noble-security and Docker CE packages from Docker's own repo, which unattended-upgrades will not apply automatically. Automatic reboot is not enabled (correct). |
| 4 | HTTPS/TLS on the preview | **PASS** | Let's Encrypt certificate, issuer `CN=YE1`, subject and SAN `SERVER_IP_DASHED.sslip.io`, valid 24 Oct 2026 05:49 GMT to 22 Jan 2027 05:49 GMT. TLS 1.2 (ECDHE-ECDSA-AES256-GCM-SHA384) and TLS 1.3 (TLS_AES_256_GCM-SHA384) only; SSL 3, TLS 1.0 and 1.1 are not offered. HTTP on the server returns `301` to `https://SERVER_IP_DASHED.sslip.io/`. HSTS is `max-age=31536000` on successful HTTPS responses. Minor: no `includeSubDomains` or `preload`; the 404 response lacked HSTS; the certificate is for the sslip.io preview name only, which is expected until the hostname cutover. |
| 5 | Admin/moderator 2FA | **FAIL** | Live database: `aa_admin` (id 1, admin) and `AliArchive` (id 2, moderator) are the only human staff accounts. `user_second_factors` count is 0 and `user_security_keys` count is 0. Built-in `system` and `discobot` are also staff and cannot use 2FA in the usual way. Site setting `enforce_second_factor` is `no`. |
| 6 | Sign-up spam protection | **PASS, with warnings** | `must_approve_users` is true. `approve_suspect_users` is true. `invite_only` is false and `allow_new_registrations` is true. `allowed_email_domains` is empty; `blocked_email_domains` is only `mailinator.com`. `max_new_accounts_per_registration_ip` is 3. Email-only local logins are on; Google, GitHub, Facebook, Twitter, Discord, LinkedIn, Apple and DiscourseConnect are all off. New-user limits and rate limits are in place (for example newuser max links 2, attachments 0; `rate_limit_create_post` 5; `unique_posts_mins` 5; `auto_silence_fast_typers_on_first_post` true). Discourse honeypot is active (`/session/hp.json` returns `value`, `challenge` and `expires_in`). Captcha is off (`discourse_captcha_enabled` false, provider none; no hCaptcha or reCAPTCHA keys). Akismet is not installed. `ai_spam_detection_enabled` is false (discourse-ai is disabled). Min password length 10, min admin password length 15. Chat is currently **on** (`chat_enabled` true). SMTP is off and non-staff email is disabled, which matches the still-pending Brevo work. |
| 7 | Discourse version and security advisories | **FAIL** | About page and `version.rb` report `2026.10.0-latest.1`. docker_manager reports `v2026.10.0-latest.1 +14` at git `eafa0d122` (23 Oct 2026 15:06 -0700, which is 23:06 GMT). Container image `local_discourse/app` was built 24 Oct 2026 06:47 GMT from base `discourse/base:2.0.20261023-1648` (Debian 13). `/var/discourse` last follows `0f4628c` from 23 Oct 2026. The container has been up since 24 Oct 2026 06:47 GMT and has not been rebuilt since. The 23 October intermediate release is present. The **10 November 2026 intermediate release** is not: `v2026.10.1` / `v2026.11.0-latest.1`, announced as critical security fixes (38 fixes listed on the `v2026.10.1` changelog). Published GitHub advisories from 10 Nov 2026 that this version does not include: **GHSA-6xwm-rw64-6mhg** (High, admin takeover via user API keys; default TL0 can create user API keys, and this site sets `user_api_key_allowed_groups` to `1|2|10`), **GHSA-rj3x-4hxh-9859** (High, cross-group inbox email reply bypass), **GHSA-5549-q35w-w4m6** (High, unbounded search-term DoS), plus moderate and low issues (inactive profile disclosure, ReDoS, topic publishing, unauthenticated RSA DoS, chat watched-word HTML injection, and others). Chat is enabled; watched words are currently empty, so the low chat issue does not apply unless a wildcard watched word is added before the upgrade. docker_manager is installed. |
| 8 | Noindex status | **PASS, with a launch caveat** | `allow_index_in_robots_txt` is false. Full GETs (not HEAD) with a browser user agent, pinned to `SERVER_IP`, showed `X-Robots-Tag: noindex, nofollow` on `/`, `/t/how-we-check-our-facts/115`, `/t/…/115/print`, `/u/`, `/u/aa_admin`, `/tags`, `/search`, `/latest?page=2`, `/robots.txt` and a 404. No HTML `<meta name="robots">` tag was present; indexing currently depends on the HTTP header, which Google and Bing honour. `robots.txt` allows Googlebot on `/` and disallows `/uploads/*`, and disallows all other user agents on `/`. That is Discourse's usual pre-index behaviour: Googlebot can fetch pages and then see the noindex header. `/search` is not in the nginx noindex map, but it is noindexed today by Discourse's global setting. **Before lifting noindex at launch, add `/search` to the nginx map** or it may become indexable. |
| 9 | Hetzner backup add-on | **FAIL** | Server `backup_window` is `null`. Snapshot list is empty. No volumes. Delete and rebuild protection are both off. Discourse application backups are enabled locally (daily window 03:30, keep 5, with uploads) and copies exist on this box and on the owner's PC, but those are not a Hetzner disk snapshot. |
| 10 | Latest backup, hash and restore test | **PASS (partial restore; backup predates the rename)** | Box copy `/workspace/aliarchive/backups/ali-archive-2026-11-16-130036-v2026-10-0-latest-1-20261020161054.tar.gz` SHA-256 is `a93944b0768c7d070e58ce561eeae7059e96c3e6a62a397dd60bc3f9f8fb7475`, matching the 16 Nov PC verification. `gzip -t` passed. The tar contains `dump.sql.gz` (about 18 MB) plus 160 upload files. The SQL dump is a complete PostgreSQL 18.6 dump (started 16 Nov 2026 13:00:36 UTC, “dump complete” at 13:00:37 UTC, 394 COPY tables). It was loaded into a throwaway `postgres:18` container on this box, then the container was removed. Core counts: 115 topics, 130 posts, 4 users, 13 categories, 161 uploads, 194 post revisions. Some extension objects failed to restore (`discourse_functions` schema, `halfvec` / embedding tables) because pgvector and related extensions were not installed in the throwaway database; discourse-ai is disabled on the forum anyway. **This was a lightweight logical restore of the SQL dump, not a full Discourse application restore, and it was not run on the live server.** The dump still has the admin username `damon_admin`, so this backup was taken before the rename to `aa_admin`. Take a fresh backup before any upgrade or go-live work. |
| 11 | Secrets in GitHub | **PASS** | Private repo `damonshetty/aliarchive-forum`, 39 commits scanned with gitleaks 8.30.1 (`--log-opts=--all`, redacted). No leaks found. `.gitignore` covers `.apikey`, `.hcloud_token`, `*token*`, `ssh/`, `for-damon/`, `admin-credentials.txt`, `*credentials*.txt`, `secrets*`, `backups/`, `*.tar.gz`, `.env`, `*.pem` and `id_*`. `git check-ignore` confirms those paths are ignored. None of them appear in `git ls-files` or in history. |

## Recommended fixes (do not apply until the owner agrees)

Ranked by severity. None of these have been applied.

1. **Critical — upgrade Discourse through the 10 November 2026 security release.** After a fresh Discourse backup (and, ideally, a Hetzner snapshot), rebuild to at least `v2026.10.1` or current `latest` (`v2026.11.0-latest.1` or newer). This closes the published High issues, including user-API-key account takeover on a site that allows TL0 to create user API keys. Do not do this without the owner's yes. Combine it with the kernel reboot if convenient, and expect a short outage.
2. **High — turn on two-factor for staff.** Enable 2FA (TOTP or a security key) on `aa_admin` and `AliArchive`, then set `enforce_second_factor` to `staff` or `all`. Keep backup codes somewhere safe off the server.
3. **High — turn on Hetzner backups or regular snapshots, and take a fresh app backup now.** The add-on is off and there are no snapshots. The current app tarball predates the `aa_admin` rename. The PC copy is good disaster recovery, but it is not a replacement for a provider snapshot. Also consider enabling Hetzner delete/rebuild protection.
4. **High — planned reboot** to run kernel `6.8.0-149-generic` and finish the libc6 upgrade. The forum will be down briefly. Do not enable unattended automatic reboot.
5. **Medium — rotate the `content-import` API key** as already planned in `notes/launch/key-rotation-plan.md`. There is still one unscoped admin API key (id 1, description `content-import`, no IP allow-list). Create scoped keys, then revoke the old one. Do not log or commit the new secret.
6. **Medium — tighten sign-up before the forum is public.** Enable Discourse captcha (or hCaptcha) and widen the disposable-email blocklist beyond `mailinator.com`. Keep `must_approve_users` on for TL0 at launch, as already agreed.
7. **Medium — decide whether chat stays on.** It is on today. If it stays on, upgrade first. If it goes off, turn it off in site settings after the owner decides (still needs his yes).
8. **Low — add `/search` to the nginx noindex map** before the launch indexing step, so search result pages stay out of Google when topic noindex is lifted.
9. **Low — SSH and fail2ban hardening:** disable X11 forwarding, consider a shorter login grace and a `ClientAliveInterval`, and raise the fail2ban `bantime` above 10 minutes. Optionally restrict SSH to known source IPs, but only after confirming a backup access path.
10. **Low — pending packages.** Install the `sosreport` security update. Plan Docker CE updates carefully, not as an unattended surprise immediately before launch; they should be part of a maintenance window.
11. **Low — HSTS on error responses**, and `includeSubDomains` only after the real hostname is live (the current certificate is preview-only).
12. **Operational, not a server change today:** SMTP is disabled and non-staff email is off until Brevo is configured. Contact email and company name are still empty, which matches the legal-page placeholders still waiting on the owner.

## Go-live items still waiting on the owner

These were already known and were not unblocked by this audit:

- **123 Reg DNS:** A records for the apex and `www` to `SERVER_IP`, AAAA recommended to `SERVER_IPV6`, plus Brevo SPF, DKIM and DMARC, and a Search Console TXT record.
- A **Brevo** account, and SMTP details for launch (today `enable_smtp` is false).
- Where **legal@** should forward.
- The **operator name and contact address** for the legal pages (those pages still have placeholders and a draft banner).
- Approval of the **photo rules** (`[ALI PHOTO RULES TBC]`).
- **Chat on or off** (currently on).
- **Search Console** sign-in.

The owner also still needs to review the wave-1 topics before noindex is lifted. Do not change DNS, spend money, or go live without his yes.

## Launch-day steps (from the existing runbook; not started)

These stay for launch day, after the blockers above and after the owner's yes:

1. Snapshot plus a fresh Discourse backup (runbook section 1).
2. Hostname cutover in `app.yml` to `aliarchive.org` and a container rebuild, then Let's Encrypt for the real name.
3. 301 from the sslip.io preview hostname to `aliarchive.org`.
4. SMTP, legal@ forwarding, and confirm social logins and DiscourseConnect stay off.
5. Search Console verification.
6. **Indexing step**, only after the owner's review: lift noindex on the agreed 54 wave-1 topics, the 7 legal pages, the homepage and `/t/115`. Keep `/search`, `/u/`, `/tags` and similar off the index (add `/search` to the nginx map first).
7. **Key rotation** per `notes/launch/key-rotation-plan.md`.
8. Post-launch checks, with the rollback steps in the runbook if needed.

If the Discourse security upgrade and the kernel reboot have not been done before launch day, do them in this same maintenance window, before or as part of the rebuild, not after the site is announced.

## Notes on the check itself

- HTTP requests to `http://SERVER_IP_DASHED.sslip.io/` from this box can be hijacked by local DNS to `198.18.0.1` (a Pingora 500). All HTTP and HTTPS evidence above was collected with `--resolve` to `SERVER_IP`, or by connecting to that address directly. The server itself returns a 301 from HTTP to HTTPS.
- No API keys, tokens, passwords or private keys are included in this file. Temporary restore files and the throwaway Postgres container were removed after the test.

## Update applied 17 November 2026

The owner approved only fix 1: a fresh Discourse backup, one Hetzner snapshot, a Discourse upgrade to a release that includes the 10 November 2026 security fixes, and a reboot. Nothing else from the audit was changed (no Hetzner backup add-on, no two-factor enforcement, no DNS, no other settings). Times below are GMT (Europe/London, UTC+0).

### Baseline (before the work)

Recorded at 16:03–16:04 GMT.

- Discourse: `2026.10.0-latest.1` (git `eafa0d122`, described as `v2026.10.0-latest.1-14-geafa0d122`)
- Kernel: `6.8.0-138-generic`, `/var/run/reboot-required` present
- Counts: topics 115 (all with `deleted_at` null), posts 130 (all with `deleted_at` null), users 4, categories 13. Users and categories have no `deleted_at` column, so those are total rows.
- `X-Robots-Tag: noindex, nofollow` was present on `/`, `/t/115` (301), `/t/how-we-check-our-facts/115`, `/t/…/115/print`, `/u/`, `/u/aa_admin`, `/tags`, `/search`, `/latest?page=2`, `/robots.txt` and the 404 path `/this-path-should-404-aa-audit-2026-11-17`.
- `app.yml` SHA-256 `243eb70f541d7428757b866ad875ba1318009d6b45a36147192804734534b7e3` (noindex hooks present; this file is gitignored and was not changed).

### Discourse backup

- Taken on the server with `discourse backup` (uploads included) at 16:04:23–16:04:26 GMT. Result: `[SUCCESS]`.
- Filename: `ali-archive-2026-11-17-160423-v2026-10-0-latest-1-20261020161054.tar.gz`
- Size: 39,595,347 bytes (about 38 MB)
- SHA-256: `17f795290095d67fa72faa009a60f21afe9b817e33cf33b277410a3f9cd7b7f0`
- Downloaded to `/workspace/aliarchive/backups/`. `gzip -t` passed. The archive contains `dump.sql.gz` and 160 upload objects (161 entries).
- Discourse keeps a maximum of 5 local backups, so the 10 November file was rotated off the server when this one was created. Copies of later backups, including this one, remain on the box and on the PC.
- PC copy: split into five 8 MB parts, copied with CopyFromBox to the owner's PC backup folder (backups) (path in the local private notes), joined in PowerShell, SHA-256 and size matched, then the parts were deleted on the PC and on the box. Verified.

### Hetzner snapshot

- One live snapshot, description `pre-security-update-2026-11-17`.
- Image id: `457502552`
- Created 16:05:36 GMT, status `available` shortly afterwards.
- Stored size: about 4.47 GB (`image_size` 4.472017786132812); disk size 40 GB.
- After creation: still exactly one snapshot, and the backup add-on is still off (`backup_window` remains null). Delete/rebuild protection was not changed.

### Discourse upgrade

- `/var/discourse` was fast-forwarded `0f4628c` → `c89cce3` (`c89cce3546b724878d7ab158bbd9478cf0a7b507`, 17 Nov 2026 09:43 GMT, default base image `discourse/base:2.0.20261117-0016`).
- `app.yml` hash was unchanged after `git pull` and after the rebuild. The nginx noindex hooks were written into the new image during the rebuild.
- `./launcher rebuild app` ran 16:06:32–16:10:47 GMT and exited 0. The old container kept serving until it was removed at 16:10:47 GMT; the new container started then. The preview returned HTTP 503 at 16:11:10 and HTTP 200 at 16:11:16.
- The only rebuild warning was the usual MaxMind notice (no MaxMind account is configured). That is not a rebuild failure.

### Reboot

- `sudo reboot` was issued at 16:11:29 GMT.
- SSH was back at 16:11:52 GMT. The Discourse container had already auto-started (`restart=always`; started 16:11:49 GMT).
- The preview returned 502/503 until HTTP 200 at 16:12:18 GMT.
- New kernel: `6.8.0-149-generic` (`#149-Ubuntu`, 23 Oct 2026). `/var/run/reboot-required` is gone.

### Verification against the baseline

| Check | Result |
|-------|--------|
| Site loads at `https://SERVER_IP_DASHED.sslip.io` | Yes. HTTP still 301s to HTTPS. |
| New Discourse version | `2026.11.0-latest.1` (git `452a0dade`, described as `v2026.11.0-latest.1-222-g452a0dade`, 17 Nov 2026 15:41 GMT). This history contains the `v2026.11.0-latest.1` tag from 10 Nov 2026, which is the patched release for GHSA-6xwm-rw64-6mhg, GHSA-rj3x-4hxh-9859 and GHSA-5549-q35w-w4m6 (also patched in `v2026.10.1`). |
| Counts | Unchanged: 115 topics, 130 posts, 4 users, 13 categories. |
| Noindex | `X-Robots-Tag: noindex, nofollow` still present on every baseline URL, including `/search` and the 404. |
| `must_approve_users` | Still true. `enforce_second_factor` is still `no`. `allow_index_in_robots_txt` is still false. Chat is still on. SMTP is still off. |
| Admin API | Works as `aa_admin` (site settings and user id 1 both returned HTTP 200). |
| Firewall / ufw | Unchanged: Hetzner `<hetzner-firewall-name>` (22/80/443), ufw the same, public listeners still 22/80/443 only. |
| Backup add-on | Still off. |

### Downtime

Two short windows, both on 17 Nov 2026:

1. Container swap at the end of the rebuild: about 16:10:47–16:11:16 GMT (29 seconds).
2. Reboot: about 16:11:29–16:12:18 GMT (49 seconds).

Total time the site was offline: about 1 minute 18 seconds. The rebuild itself ran for about 4 minutes, but the old container kept serving until the swap.

### Problems and leftovers

- None that blocked the update. The MaxMind warning during the rebuild is expected without a MaxMind licence and was not treated as a failure.
- The 10 November Discourse backup was rotated off the server by the keep-5 policy when the new backup was created; the new backup is on the box and on the PC.
- No one-time scripts were left on the server. Split parts were deleted after the PC hash check.
- Fixes 2–12 from the audit were not applied, as agreed.


## Staff two-factor, API key rotation, and captcha (17 November 2026)

The owner approved these in his own words: “Security fixes. Ok do 1 … 3. Ok do that.” He declined the Hetzner backup add-on for now (“Don’t think we need those backups just yet we can do them locally right?”). Work started after the security update recorded above. No DNS changes, no Hetzner snapshot, and no copy of this backup to the PC.

### Pre-change backup

- Server command: `sudo docker exec app bash -lc "discourse backup"` (uploads included).
- File: `ali-archive-2026-11-17-162543-v2026-11-0-latest-1-20261113163304.tar.gz`
- Size: 41,411,471 bytes
- SHA-256: `d48caef2b787a6364d16ce5f2c31b50b991f0cc3c2bd888f3469feb5dcd0daf4`
- Stored on the server and at `/workspace/aliarchive/backups/` on the box. `gzip -t` was OK. No PC copy, as agreed.
- Discourse keep-5 rotation removed an older server copy when this backup was created (the 15 Nov 00:52 backup was among those rotated off the server).

### Fix 1 — enforce two-factor for staff

- Setting `enforce_second_factor` was `no`. It was changed to `staff` (PUT 204) and re-read as `staff`. The other values on this version are `no` and `all`.
- No TOTP or security key was enrolled for `aa_admin` or anyone else. The owner will set up his own authenticator at his next interactive sign-in.
- Admin API calls with an API key still work after the change. Confirmed as `aa_admin` before and after: GET `/about.json` (version `2026.11.0-latest.1`), GET `/latest.json`, GET `/admin/users/1.json` and `/admin/users/2.json` (HTTP 200). Enforcement applies to interactive logins only, not API or DiscourseConnect.
- The AliArchive staff account is used only through the API, and only as the public author after a change-owner call. A request that sends `Api-Username: AliArchive` with an `aa_admin`-owned key still returns 403 `invalid_access`. That is existing Discourse behaviour, not a 2FA regression. The content tools post as `aa_admin` and then change the owner to `AliArchive`; that path still works (see the key tests below).

**What the owner will see at his next interactive sign-in as `aa_admin`:** after a successful password login, Discourse will not let him use the rest of the site until he adds two-factor. He will be taken to `/u/aa_admin/preferences/second-factor`. The notice is: “You are required to enable two-factor authentication before accessing this site.” He can add a TOTP app with the “Add Authenticator.” button, or add a security key. He can still log out. The same staff rule would apply if anyone signed in interactively as `AliArchive`.

### Fix 3a — API key rotation

Followed `notes/launch/key-rotation-plan.md`. New keys were created and tested before the old key was revoked. Values are only in the gitignored files named below and are not recorded here.

- **`aa-content` (id 2):** granular, user `aa_admin`. Scopes: `topics` (read, read_lists, write, update, change_owner), `posts` (edit, list), `revisions` (read, modify), `uploads` (create), `categories` (list, show), `search` (show, query). `read_lists` and `change_owner` were added beyond the original plan so GET `/latest.json` and the existing change-owner tooling work. Stored in `.apikey`.
- **`aa-theme` (id 3):** global / unrestricted, user `aa_admin`. This Discourse version (`2026.11.0-latest.1`) still has no `themes` scope. Stored in `.apikey-theme`. `deploy_theme.sh` now reads that file. `.apikey-theme` was added to `.gitignore` before the file was written.
- Tests with `aa-content`: GET `/latest.json` HTTP 200; created staff PM topic 116 / post 131 (title “API key rotation test (17 Nov 2026) — please ignore”); edited the post; hid a revision at `/posts/131/revisions/2/hide.json` (HTTP 200; the same path without `.json` returned 404); change-owner to `AliArchive` HTTP 200.
- Tests with `aa-theme`: exported theme id 2 (HTTP 200, 94,749 bytes) and re-imported the same zip (HTTP 201). The theme name stayed “Ali Archive” and `updated_at` stayed `2026-10-24T07:34:08.840Z` — a true no-op, no visual change.
- **`content-import` (id 1)** was then revoked at 16:29:02 GMT on 17 Nov 2026 (the revoke call had to use `aa-theme`, because the scoped `aa-content` key cannot hit the admin revoke route). A request with the old key now returns 403 `invalid_access`. Both new keys still work after the revoke. The old key is not stored on the box.
- Tooling in `/workspace/aliarchive` that posted with `.apikey` now uses the new `aa-content` key by reading the same filename. Theme deploys use `.apikey-theme`.

### Fix 3b — captcha on sign-up (research; not enabled)

This Discourse version already ships the bundled `discourse-captcha` plugin, but it is disabled. The only providers are `hcaptcha`, `recaptcha_v2`, `recaptcha_v3`, and `none`. Every real provider needs a third-party site key and secret key. There is no self-contained / built-in captcha that can be turned on without an external account, so captcha was not enabled.

Once the owner has site and secret keys, enabling captcha is an admin setting change, not an `app.yml` plugin install or a rebuild — the plugin is already in the image.

**Recommendation:** use official [hCaptcha](https://www.hcaptcha.com/pricing) on the **Basic** (free) plan. It is a first-class provider in the bundled plugin, and Basic is free for most sites. reCAPTCHA v2 or v3 would also work and also has a free tier, but hCaptcha is the simpler official fit. Cloudflare Turnstile is not a listed provider in this version.

What the owner would need to do:

1. Create a free hCaptcha account at https://www.hcaptcha.com/ and add a site for the current preview host `SERVER_IP_DASHED.sslip.io` (add `aliarchive.org` later, when DNS points there).
2. Copy the site key and secret key into Discourse Admin → Settings (the captcha / hCaptcha fields), set the provider to `hcaptcha`, and enable the plugin.
3. Confirm the sign-up page shows the widget, without changing `must_approve_users` or lifting noindex.

Official plugin notes: https://meta.discourse.org/t/discourse-captcha/291383

### Research only (no action)

**123 Reg email forwarding.** Official help says email forwarding is not included free with a domain registration alone. 123-Reg forwarding is set up from a mailbox, and you need at least one paid mailbox / email quota on the domain before you can create a forwarder. To send `legal@aliarchive.org` to `<owner personal address>`, the owner would first buy a 123-Reg mailbox on the domain, then add a forwarder from `legal@` to the Hotmail address. Sources: [Email forwarding explained](https://www.123-reg.co.uk/support/email/email-forwarding-explained/) and [Purchasing and configuring your 123 Reg mailbox](https://www.123-reg.co.uk/support/email/purchasing-and-configuring-your-123-reg-mailbox/).

**Brevo Free plan (transactional).** Official pricing and the Free-plan FAQ state that the Free plan allows **300 email sends per day**, and that this daily limit includes transactional email. Unused sends do not roll over. Up to 1,000 extra transactional emails can sit in a retry queue if the daily cap is hit. The Free plan is free forever and does not require a card; the “Sent with Brevo” sticker cannot be removed on Free. Sources: [Brevo pricing](https://www.brevo.com/pricing/) and [What are the limits of the Free plan?](https://help.brevo.com/hc/en-us/articles/208580669-FAQs-What-are-the-limits-of-the-Free-plan).

### Leftovers from this work

- Hetzner backup add-on: still off, as the owner asked.
- Captcha: not enabled; waiting on a third-party account and keys.
- No TOTP enrolled.
- SSH, GitHub, Hetzner token, and password rotation from the key-rotation plan were not started.
- No one-time scripts were left on the server. Temporary test files on the box were removed. A leftover copy of the new content key was deleted after `.apikey` was in place.
