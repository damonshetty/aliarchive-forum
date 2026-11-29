# Key rotation plan

Discourse API keys were rotated on 17 November 2026 (see the
update appended to `security-readiness-2026-11-17.md`). The old
`content-import` key (id 1) is revoked. The live keys are only in
the gitignored files `.apikey` (`aa-content`) and `.apikey-theme`
(`aa-theme`). Values are never recorded here — names, scopes,
fingerprints and file locations only.

The other launch-day rotations (SSH, GitHub, Hetzner, passwords,
SMTP) are still waiting and must not be started until they are
agreed.

The working copies of secrets live in gitignored files on the box
and must stay out of the repository: `.apikey`, `.apikey-theme`,
`ssh/id_ed25519`, `.hcloud_token`, `admin-credentials.txt`,
`aliarchive-account-credentials.txt`, `secrets-for-damon.txt`, and
`for-damon/`.

## Inventory

### 1. Discourse API keys (rotated 17 Nov 2026)

**Revoked:** `content-import` (id 1), user `aa_admin`, previously
unrestricted. Revoked at 16:29 GMT on 17 Nov 2026. A request with
the old key now returns 403 `invalid_access`. It is not stored on
the box.

**Live — `aa-content` (id 2)**

- User: `aa_admin` (user id 1)
- Scope mode: granular
- Scopes: `topics` (read, read_lists, write, update, change_owner),
  `posts` (edit, list), `revisions` (read, modify), `uploads`
  (create), `categories` (list, show), `search` (show, query).
  `read_lists` and `change_owner` were added on top of the original
  plan so GET `/latest.json` and the existing change-owner tooling
  work.
- Stored in: gitignored `.apikey` only. `deploy_theme.sh` no longer
  uses this file.
- Used by: `content/aa_post.py`, `post_content.py`,
  `content/post_starter.py`, `content/entourage/post.py`,
  `thumbnails/post.py` (and the photo helpers that import
  `post_content.py`).
- Tested on 17 Nov 2026: GET `/latest.json`; created staff PM
  topic 116 / post 131, edited it, hid a revision, and changed the
  post owner to `AliArchive`.

**Live — `aa-theme` (id 3)**

- User: `aa_admin` (user id 1)
- Scope mode: global (unrestricted). This Discourse version
  (`2026.11.0-latest.1`) still has no `themes` scope.
- Stored in: gitignored `.apikey-theme` only.
- Used by: `deploy_theme.sh` only.
- Tested on 17 Nov 2026: exported theme id 2 and re-imported the
  same zip (no visual change; the theme's `updated_at` stayed
  24 Oct 2026).

Allowed IPs: none on either key (the box has no stable egress
address). Recreate immediately if either key leaks.

### 2. SSH key — `<ssh-key-label-0>`

- Type: Ed25519
- Comment: `<ssh-key-label-0>`
- Fingerprint: `SHA256:<key-fingerprint>`
- Installed as the only key in `~<admin-user>/.ssh/authorized_keys` and in
  `/root/.ssh/authorized_keys`
- Private key on the box: gitignored `ssh/id_ed25519`
- The gitignored file `for-damon/aliarchive-server-key` is the same
  key (same fingerprint), not a separate personal key
- Used by: all server SSH, and `content/aa_post.py` for Rails console
  work (for example changing post owners)

### 3. GitHub token — `GITHUB_TOKEN`

- Present in the box environment; not stored in the repository
- Account: `damonshetty`
- Kind: classic personal access token
- Scopes: `repo` (the environment also reports `read:org` as missing,
  which we do not need for `damonshetty/aliarchive-forum`)
- Used by: `git push` to the private repo `damonshetty/aliarchive-forum`
  (via the `gh` credential helper)

### 4. Hetzner Cloud API token

- File: gitignored `.hcloud_token`
- Also listed (label only) in `secrets-for-damon.txt`
- Project: Ali Archive
- Used for: Hetzner Cloud API (server and snapshots). There is no
  Hetzner token in the Discourse container.

### 5. Discourse account passwords (not API keys, rotate at launch)

- `aa_admin` — admin account, formerly `damon_admin` (gitignored `admin-credentials.txt`)
- `AliArchive` — staff account, user id 2, public author of first
  posts (gitignored `aliarchive-account-credentials.txt`)

### 6. Other secrets and credentials that exist or will exist

- `DISCOURSE_SMTP_PASSWORD` in `/var/discourse/containers/app.yml`
  (not in git). The committed template uses the placeholder
  `[SMTP_PASSWORD]`. Replace this with the Brevo SMTP password when
  mail is configured; do not commit the real value.
- `LETSENCRYPT_ACCOUNT_EMAIL` is `damon@aliarchive.org` (an address,
  not a secret).
- `DISCOURSE_DEVELOPER_EMAILS` is `damon@aliarchive.org`.
- OAuth / DiscourseConnect client secrets: all unset, and the related
  logins are already off (`enable_google_oauth2_logins`,
  `enable_facebook_logins`, `enable_twitter_logins`,
  `enable_github_logins`, `enable_discord_logins`,
  `sign_in_with_apple_enabled`, `enable_discourse_connect` are false).
- No Cloudflare, Brevo API, or Search Console tokens exist yet.
- No GitHub Actions repository secrets are used for this project.

## What we keep, and how it should be scoped down

Revoke the old secret only after the new one is in place and a test
has succeeded. Discourse API keys were rotated on 17 Nov 2026; the
other secrets below are still waiting.

| Secret | Keep? | Launch scope |
|---|---|---|
| Discourse `content-import` (id 1) | **Done 17 Nov 2026 — revoked** | Replaced by `aa-content` and `aa-theme` |
| Discourse key `aa-content` (id 2) | **Done 17 Nov 2026 — live** | User `aa_admin`. Granular scopes: `topics` (read, read_lists, write, update, change_owner), `posts` (edit, list), `revisions` (read, modify), `uploads` (create), `categories` (list, show), `search` (show, query). Stored in `.apikey`. |
| Discourse key `aa-theme` (id 3) | **Done 17 Nov 2026 — live** | Unrestricted (still no `themes` scope in `2026.11.0-latest.1`). Stored in gitignored `.apikey-theme`. Used only in `deploy_theme.sh`. Recreate immediately if it leaks. |
| SSH `<ssh-key-label-0>` | Yes, for box tooling | Keep this comment and a current private key only on the box. Add a **new, separate** personal key for the owner. Because `for-damon/` currently holds a copy of the box key, rotate `<ssh-key-label-0>` once the owner's personal key is installed and a new box key is tested. |
| `GITHUB_TOKEN` | Replace the classic PAT | Fine-grained token limited to `damonshetty/aliarchive-forum`, permissions: Contents (read/write) and Metadata (read). Do not store it in git. The repo stays private. |
| Hetzner Cloud token | Replace | New token on the Ali Archive project only, Read & Write (snapshots need write). Do not grant it on other Hetzner projects. |
| `aa_admin` / `AliArchive` passwords | Keep the accounts, change the passwords | After the site is stable on aliarchive.org. Update the gitignored credential files only. |
| SMTP password | Set once, when Brevo is ready | Brevo SMTP credentials in `app.yml` only, then a rebuild. |

## Launch-day steps (in this order)

Steps 2–4 (Discourse API keys) were completed on 17 Nov 2026, after a fresh Discourse backup on the server and the box (no Hetzner snapshot and no PC copy for this rotation). Steps 5–9 are still waiting. Do not start those until they are agreed.

1. Take the launch snapshot and Discourse backup described in
   `runbook.md`, and confirm they are copied off the server.
2. **Discourse `aa-content`:** **Done 17 Nov 2026.** Created as `aa_admin` with the granular scopes above, stored in `.apikey`. Read, write, hide-revision and change-owner tests succeeded (staff PM topic 116).
3. **Discourse `aa-theme`:** **Done 17 Nov 2026.** Created as an unrestricted `aa_admin` key, stored in `.apikey-theme`. `deploy_theme.sh` now reads that file. Export and re-import of theme id 2 succeeded with no visual change.
4. **Revoke `content-import` (id 1):** **Done 17 Nov 2026.** A request with the old key is rejected with 403. If a new scoped key ever fails, un-revoke or recreate **before** deleting the replacement (id 1 can be un-revoked in the admin UI only if Discourse still holds the raw secret; assume it does not, and create a new key instead).
5. **SSH:** generate a new Ed25519 key for the owner and add its public
   half to `~<admin-user>/.ssh/authorized_keys` (and root only if he needs
   it). Confirm the owner can log in with the new key. Then generate a
   new `<ssh-key-label-0>` key, install its public half next to the owner's,
   update the gitignored `ssh/id_ed25519` on the box, and test a
   login from the box. Only then remove the old public key from
   `authorized_keys`. Delete or shred the old private copies,
   including `for-damon/aliarchive-server-key` once the owner has his
   own key. Do not commit private keys.
6. **GitHub:** create the fine-grained token, switch the box
   environment / `gh auth` over to it, `git ls-remote` and a no-op
   fetch against `damonshetty/aliarchive-forum`, then revoke the old
   classic PAT in GitHub → Settings → Developer settings.
7. **Hetzner:** create a new project token, replace `.hcloud_token`
   and the owner's copy, run a read-only `hcloud server list` (or the
   equivalent in the console), then revoke the old token in the
   Hetzner Cloud console.
8. **Passwords:** after the site has been up on aliarchive.org and
   mail works, change the `aa_admin` and `AliArchive` passwords
   in the Discourse UI and update the gitignored credential files.
9. When Brevo is configured, set `DISCOURSE_SMTP_PASSWORD` in
   `app.yml` (quoted if it contains `#`), rebuild, send a test mail,
   and do not commit the password.

## What this plan does not do

- It does not print or copy secret values into the repository.
- It does not add API keys to the public employer README.
- It does not rotate SSH, GitHub, Hetzner, passwords or SMTP until those steps are agreed.

If a key is ever pasted into chat or committed, revoke it immediately
and treat the replacement as an unplanned rotation, even before launch.
