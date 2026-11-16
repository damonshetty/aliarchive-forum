# Key rotation plan

Do not revoke or rotate anything yet. This is the launch-day plan only.
Values are never recorded here — names, scopes, fingerprints and file
locations only.

The working copies of secrets live in gitignored files on the box and
must stay out of the repository: `.apikey`, `ssh/id_ed25519`,
`.hcloud_token`, `admin-credentials.txt`,
`aliarchive-account-credentials.txt`, `secrets-for-damon.txt`, and
`for-damon/`.

## Inventory (16 Nov 2026)

### 1. Discourse API key — `content-import`

- Admin UI description: `content-import`
- Discourse id: `1`
- User: `aa_admin` (user id 1; renamed from `damon_admin` on 16 Nov 2026, same account and API key)
- Scopes: none attached. This is an unrestricted key (all admin API
  actions). This Discourse version (2026.10.0) has no granular scope
  for theme export/import, which is why the key was left global during
  the build.
- Allowed IPs: none (any source)
- Created: 24 Oct 2026 07:19 UTC (07:19 Europe/London)
- Last used (as of this plan): 15 Nov 2026 01:27 UTC (01:27 Europe/London)
- Stored in: gitignored `.apikey` (and the same value was given to
  Damon in the gitignored secrets file)
- Used by our tooling: `content/aa_post.py` (create/edit posts, hide
  revisions), `deploy_theme.sh` (theme export/import),
  `post_content.py`, `content/post_starter.py`,
  `content/entourage/post.py`, `thumbnails/post.py`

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
has succeeded. Nothing below is done until launch day.

| Secret | Keep? | Launch scope |
|---|---|---|
| Discourse `content-import` (id 1) | No — replace, then revoke | Split into the two keys below |
| New Discourse key `aa-content` | Yes, this is the one tooling keeps | User `aa_admin`. Granular scopes only: `topics` (read, write, update), `posts` (edit, list), `revisions` (read, modify), `uploads` (create), `categories` (list, show), `search` (show, query). That covers posting, edits and hiding revisions. Optional IP allow-list only if the box gets a stable egress address. |
| New Discourse key `aa-theme` | Yes, theme deploys only | Unrestricted (no `themes` scope exists in this Discourse version). Store separately from `aa-content` (for example gitignored `.apikey-theme`). Use only in `deploy_theme.sh`. Recreate immediately if it leaks. |
| SSH `<ssh-key-label-0>` | Yes, for box tooling | Keep this comment and a current private key only on the box. Add a **new, separate** personal key for Damon. Because `for-damon/` currently holds a copy of the box key, rotate `<ssh-key-label-0>` once Damon's personal key is installed and a new box key is tested. |
| `GITHUB_TOKEN` | Replace the classic PAT | Fine-grained token limited to `damonshetty/aliarchive-forum`, permissions: Contents (read/write) and Metadata (read). Do not store it in git. The repo stays private. |
| Hetzner Cloud token | Replace | New token on the Ali Archive project only, Read & Write (snapshots need write). Do not grant it on other Hetzner projects. |
| `aa_admin` / `AliArchive` passwords | Keep the accounts, change the passwords | After the site is stable on aliarchive.org. Update the gitignored credential files only. |
| SMTP password | Set once, when Brevo is ready | Brevo SMTP credentials in `app.yml` only, then a rebuild. |

## Launch-day steps (in this order)

Do not start revocation at step 1. Create and test first.

1. Take the launch snapshot and Discourse backup described in
   `runbook.md`, and confirm they are copied off the server.
2. **Discourse `aa-content`:** in Admin → API, create the key with the
   scopes in the table above, as `aa_admin`. Put the new value in
   `.apikey` (and only there). Run a harmless read (for example GET
   `/latest.json`) and one cheap write against a staff test post, then
   hide that revision, to prove edits and revision-hiding still work.
3. **Discourse `aa-theme`:** create the unrestricted key, description
   `aa-theme`, store it in `.apikey-theme`. Point `deploy_theme.sh` at
   that file. Export and re-import theme id 2 (no visual change) to
   prove it works, then leave the file unused until the next theme
   deploy.
4. Only then revoke `content-import` (id 1) in the Discourse admin UI.
   Confirm our scripts no longer mention it, and that a request with
   the old key is rejected. If anything fails, un-revoke or recreate
   **before** deleting the new keys.
5. **SSH:** generate a new Ed25519 key for Damon and add its public
   half to `~<admin-user>/.ssh/authorized_keys` (and root only if he needs
   it). Confirm Damon can log in with the new key. Then generate a
   new `<ssh-key-label-0>` key, install its public half next to Damon's,
   update the gitignored `ssh/id_ed25519` on the box, and test a
   login from the box. Only then remove the old public key from
   `authorized_keys`. Delete or shred the old private copies,
   including `for-damon/aliarchive-server-key` once Damon has his
   own key. Do not commit private keys.
6. **GitHub:** create the fine-grained token, switch the box
   environment / `gh auth` over to it, `git ls-remote` and a no-op
   fetch against `damonshetty/aliarchive-forum`, then revoke the old
   classic PAT in GitHub → Settings → Developer settings.
7. **Hetzner:** create a new project token, replace `.hcloud_token`
   and Damon's copy, run a read-only `hcloud server list` (or the
   equivalent in the console), then revoke the old token in the
   Hetzner Cloud console.
8. **Passwords:** after the site has been up on aliarchive.org and
   mail works, change the `aa_admin` and `AliArchive` passwords
   in the Discourse UI and update the gitignored credential files.
9. When Brevo is configured, set `DISCOURSE_SMTP_PASSWORD` in
   `app.yml` (quoted if it contains `#`), rebuild, send a test mail,
   and do not commit the password.

## What this plan does not do

- It does not revoke or regenerate anything now.
- It does not print or copy secret values into the repository.
- It does not add API keys to the public employer README.

If a key is ever pasted into chat or committed, revoke it immediately
and treat the replacement as an unplanned rotation, even before launch.
