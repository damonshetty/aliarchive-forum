# Ali Archive launch runbook

Do only these steps on launch day. Until then the preview stays on
`https://SERVER_IP_DASHED.sslip.io`, stays `noindex`, and no DNS is
changed. There is no spend in this document except the hosting
already in place and the domain already at 123 Reg.

Defaults already agreed (16 Nov 2026): Cloudflare later; approval
required for TL0 members (already on); email-only sign-in at launch
(social logins already off; do not turn them on); repo stays private;
lift noindex only on the wave-1 topics plus the legal pages, after
the owner's review.

## 0. Before you start

The owner still needs to have, or decide:

- Brevo account and SMTP values (host, port, user, password, and the
  SPF / DKIM records Brevo displays).
- 123 Reg login, to add the DNS records below.
- A mailbox that `legal@aliarchive.org` and `damon@aliarchive.org`
  can forward to (name the destination address).
- Operator name and contact address for the legal pages (they still
  use placeholders).
- `/t/115` (How we check our facts) and the homepage `/` are in the
  first indexable wave (approved 16 Nov). Both are in
  `notes/launch/indexable-topic-ids.txt` and the launch sitemap.
- Photo rules draft, chat on/off, Google/Apple sign-in later, and
  Cloudflare later — not required for this cutover.

Current server addresses, taken from the live host (already visible
on the preview hostname):

- IPv4: `SERVER_IP`
- IPv6: `SERVER_IPV6`

## 1. Snapshot plus backup

Do this immediately before any hostname or DNS change.

1. In the Hetzner Cloud console (or `hcloud` with the project token),
   take a snapshot of the server. Wait until the snapshot is ready.
2. Official Discourse backup:

   ```bash
   ssh -i ssh/id_ed25519 -o IdentitiesOnly=yes SSH_USER@SERVER_IP \
     'sudo docker exec app discourse backup'
   ```

3. Copy the new `ali-archive-*.tar.gz` off the server (box
   `backups/` and the owner's PC). Record the SHA-256. Confirm `tar -tzf`
   lists `dump.sql.gz` and `uploads/`.
4. Keep the snapshot and the tarball until the post-launch checks
   have passed.

## 2. DNS records the owner must add at 123 Reg

Lower the TTL on existing records first if 123 Reg allows it (for
example 300 seconds), a few hours before cutover if possible.

Add or update:

| Type | Host | Value | Notes |
|---|---|---|---|
| A | `@` (apex) | `SERVER_IP` | Required |
| A | `www` | `SERVER_IP` | Required |
| AAAA | `@` | `SERVER_IPV6` | Recommended; the server has this address |
| AAAA | `www` | `SERVER_IPV6` | Recommended |
| TXT | `@` | `v=spf1 include:spf.brevo.com -all` | **Placeholder.** Replace the `include:` with whatever Brevo's dashboard shows if it differs. |
| TXT | `[BREVO_DKIM_HOST]` | `[BREVO_DKIM_VALUE]` | **Placeholder.** Copy both the host (often a `mail._domainkey` or Brevo-specific selector) and the value from Brevo after the domain is added there. |
| TXT | `_dmarc` | `v=DMARC1; p=quarantine; rua=mailto:legal@aliarchive.org` | **Placeholder.** Confirm the policy (`p=`) and the rua address with the owner. Start with `p=none` if we want to watch first. |
| TXT | `@` | `google-site-verification=[PLACEHOLDER]` | Search Console, step 10. Add the exact string Google shows, not this placeholder. |

Inbound mail: keep 123 Reg's MX (or its mailbox-forwarding MX) so
`legal@` and `damon@` can be forwarded. Do not point MX at Brevo
unless we have chosen Brevo for inbound as well. Brevo is used here
for outbound SMTP only (`noreply@aliarchive.org`).

Wait until the A record for `aliarchive.org` resolves to
`SERVER_IP` from somewhere other than the server itself before
continuing (`dig +short aliarchive.org A`).

## 3. `app.yml` hostname change and rebuild

First, on the box, fill this server's values into the committed
config. The committed files keep `SERVER_IP_DASHED` and
`[DEVELOPER_EMAILS]` as placeholders; used as they are, the sslip
redirect never matches and a rebuild asks Let's Encrypt for a name
that doesn't resolve. The script writes `server/rendered/`
(gitignored) and refuses to finish if either placeholder is left, or
if a value doesn't look like an IPv4 or email address:

```bash
SERVER_IP=<IPv4 from the local private notes> \
ALIARCHIVE_DEVELOPER_EMAILS=<developer email(s), comma-separated> \
LETSENCRYPT_EMAIL=<ACME account address> \
tools/render_server_config.sh
```

Compare `server/rendered/app.yml` with the live file and copy only
the lines below across. Never copy anything from `server/` itself
onto the server.

On the server, edit `/var/discourse/containers/app.yml` only:

- Set `DISCOURSE_HOSTNAME: aliarchive.org` (the committed
  `server/app.yml.template` already uses this value; the live file
  still has the preview `SERVER_IP_DASHED.sslip.io`).
- Confirm `LETSENCRYPT_ACCOUNT_EMAIL` is an address the owner can read
  (`damon@aliarchive.org` once forwarding works; otherwise a working
  mailbox for the ACME account).
- Fill in the SMTP block (step 6) in the same edit if the Brevo
  values are ready: `DISCOURSE_SMTP_ADDRESS`,
  `DISCOURSE_SMTP_PORT: 587` (uncomment),
  `DISCOURSE_SMTP_USER_NAME`, `DISCOURSE_SMTP_PASSWORD` (quoted if it
  contains `#`), and keep `DISCOURSE_NOTIFICATION_EMAIL:
  noreply@aliarchive.org`. Do not copy these values into git.
- Leave the always-on X-Robots-Tag `run:` hooks in place.
- Do not add the launch-only nginx files (`11-x-robots-launch-map.conf`,
  the sitemap alias, the sslip redirect) until the later steps.

Then:

```bash
sudo /var/discourse/launcher rebuild app
```

Stay on the session until it finishes. The site will be down during
the rebuild. When it returns, `https://aliarchive.org` should load
(Let's Encrypt is issued as part of this rebuild — next step).

## 4. Let's Encrypt

The live `app.yml` already includes `web.ssl.template.yml` and
`web.letsencrypt.ssl.template.yml`. The rebuild in step 3 requests
the certificate for `DISCOURSE_HOSTNAME` (`aliarchive.org`).

Check:

- `https://aliarchive.org` loads with a valid certificate, no
  browser warning.
- `http://aliarchive.org` redirects to https.

The default template issues a cert for the Discourse hostname only,
not for `www`. `http://www.aliarchive.org` can 301 to the apex (add
a small nginx `if ($host = www.aliarchive.org) { return 301
https://aliarchive.org$request_uri; }` in the server outlet if that
is not already happening). `https://www.aliarchive.org` will warn
until we add `www` to the certificate or put Cloudflare in front
(later). Do not block the launch on www HTTPS.

## 5. 301 from `sslip.io` to `aliarchive.org`

The snippet is already in the repo, and must not be installed on the
preview before cutover:

`server/nginx/outlets/server/20-sslip-redirect.conf`

After step 3, install the **rendered** copy,
`server/rendered/nginx/outlets/server/20-sslip-redirect.conf` (step 3
made it; the committed file still says `SERVER_IP_DASHED` and would
silently never match). Copy it to the server, put it into the
container outlet and reload nginx (and add the same block to the
`app.yml` `run:` hooks so a later rebuild keeps it):

```bash
# on the box
scp -i ssh/id_ed25519 -o IdentitiesOnly=yes server/rendered/nginx/outlets/server/20-sslip-redirect.conf "$SSH_HOST":
# on the server, after hostname is aliarchive.org
grep -q SERVER_IP_DASHED 20-sslip-redirect.conf && echo "STOP: unrendered placeholder" || \
sudo docker cp 20-sslip-redirect.conf app:/etc/nginx/conf.d/outlets/server/20-sslip-redirect.conf
sudo docker exec app nginx -t && sudo docker exec app nginx -s reload
```

Check `curl -sI http://SERVER_IP_DASHED.sslip.io/` is a 301 to
`https://aliarchive.org/`. HTTPS to the old name may show a
certificate warning, because the new cert is for `aliarchive.org`
only. That is expected.

## 6. SMTP settings

If the SMTP values were not filled in step 3, add them now and
rebuild again (env changes do not apply with a simple restart).

Then in Discourse `/admin/email` (or a Rails test delivery) send a
test message to the owner. Confirm it arrives from
`noreply@aliarchive.org` and is not spam-folder only. Confirm a
fresh signup would be able to receive the activation / "we will
approve your account" mail.

`SiteSetting.enable_smtp` can stay at its default; Discourse uses
the `DISCOURSE_*` env values for outbound mail.

## 7. `legal@` forwarding

At 123 Reg, create mailbox forwarding (or a mailbox) for:

- `legal@aliarchive.org` — required at launch (takedown and privacy
  contact on the legal pages).
- `damon@aliarchive.org` — already used as
  `DISCOURSE_DEVELOPER_EMAILS` and the Let's Encrypt account email.

The destination address is the owner's choice. Send a test message to
`legal@aliarchive.org` from a third-party account and confirm it
arrives. Do not skip this: the legal pages already publish that
address.

## 8. Confirm SSO and social logins stay off

These are already the live values; check them again after the
rebuild, and do not turn them on:

```ruby
SiteSetting.enable_discourse_connect        # must be false
SiteSetting.enable_google_oauth2_logins     # false
SiteSetting.enable_facebook_logins          # false
SiteSetting.enable_twitter_logins           # false
SiteSetting.enable_github_logins            # false
SiteSetting.enable_discord_logins           # false
SiteSetting.sign_in_with_apple_enabled      # false
SiteSetting.enable_local_logins             # true
SiteSetting.enable_local_logins_via_email   # true
SiteSetting.must_approve_users              # true
SiteSetting.allow_index_in_robots_txt       # still false at this point
```

On `/signup`, the page must still say that approval is required, and
must not show Google / Apple / Facebook buttons.

Chat (`chat_enabled`, currently true) is a separate decision for the owner
and is not changed by this runbook.

## 9. Search Console verification (DNS TXT)

1. In Google Search Console, add the URL-prefix or (preferred)
   domain property for `aliarchive.org`.
2. Choose DNS TXT verification. Google will show a string like
   `google-site-verification=…`.
3. Add that exact TXT record at 123 Reg (table in step 2).
4. Click verify only after the record is visible (`dig +short
   aliarchive.org TXT`).
5. Do not submit a sitemap until the indexing step (step 10) has
   been run and checked.

## 10. Indexing step (after the owner's review)

Do not run this while the site is still on the preview hostname, and
do not run it before the owner has reviewed the ID list.

Full method: `notes/launch/sitemap-staging.md`.

```bash
./tools/apply_launch_indexing.sh --apply-indexing
```

The script rebuilds the trimmed sitemap, installs the launch nginx
whitelist and sitemap aliases, reloads nginx, then sets
`allow_index_in_robots_txt = true`. It refuses if
`DISCOURSE_HOSTNAME` is not `aliarchive.org`.

Then persist the launch nginx files in the live `app.yml` `run:`
hooks, the same way `10-x-robots-map.conf` is already installed, so
a later rebuild does not drop them.

Checks (full GET, normal browser user agent), against
`https://aliarchive.org`:

- `/`, `/t/115`, `/t/40` and `/t/19` (and a legal page): **no**
  `X-Robots-Tag: noindex`.
- An off-wave topic, `/latest`, `/t/40/print`, `/latest?page=2`,
  `/u/AliArchive`, `/tags`, a 404, `/raw/40`, `/t/40.json`:
  `X-Robots-Tag: noindex, nofollow`.
- `/sitemap_1.xml` contains only the reviewed IDs.
- Only then submit `https://aliarchive.org/sitemap.xml` in Search
  Console.

## 11. Key rotation

Follow `notes/launch/key-rotation-plan.md` in the order written:
create and test the new Discourse keys, then revoke
`content-import`; add the owner's SSH key and rotate the box key; replace
the GitHub and Hetzner tokens; change the two Discourse passwords
once mail works. Do not revoke anything before its replacement has
been tested.

## 12. Rollback

If the cutover fails before indexing is flipped, the site is still
noindex and the risk is mainly downtime or a bad certificate.

1. Point `DISCOURSE_HOSTNAME` back to `SERVER_IP_DASHED.sslip.io` in
   `app.yml` and `launcher rebuild app` (Let's Encrypt will re-issue
   for the preview name).
2. Remove `20-sslip-redirect.conf` if it was installed.
3. Revert the 123 Reg A / AAAA records only if we need the apex to
   stop pointing at this server. Otherwise leave them and keep the
   preview hostname working in parallel.
4. If the rebuild left the database or uploads in a bad state,
   restore the official backup taken in step 1 (`discourse restore
   <filename>` inside the container) and, if needed, rebuild the
   Hetzner snapshot onto a new (or the same) server.
5. If indexing had already been flipped: set
   `SiteSetting.allow_index_in_robots_txt = false` first (see
   `sitemap-staging.md`). That restores the site-wide noindex
   header immediately, even before a rebuild.

## 13. Post-launch checks

Work through this list on `https://aliarchive.org` with a normal
browser user agent, full GET requests, after steps 1–11:

- Homepage loads, footer is present, "How we check our facts" and
  Legal & takedown links work, unofficial disclaimer is visible.
- `/t/40`, `/t/115`, a sample of wave-1 topics, and the seven legal
  pages load.
- `/signup` still shows approval required and email-only sign-in.
- `http://` apex redirects to `https://`.
- `http://SERVER_IP_DASHED.sslip.io/` is a 301 to `https://aliarchive.org/`.
- Test mail from `/admin/email` arrives.
- A message to `legal@aliarchive.org` arrives at the owner's chosen
  mailbox.
- Indexing checks from step 10 still pass.
- No personal name of the owner on public pages; legal pages
  show the operator name the owner approved, not a leftover
  `[OPERATOR NAME]` placeholder.
- `tools/link_sitemap_check.py` (point it at the new host first) and
  `tools/brand_lint.py` are clean enough to ship.
- Repo is still private.
- New API keys and tokens from step 11 work; the old
  `content-import` key is revoked.

## Related files

- `notes/launch/key-rotation-plan.md`
- `notes/launch/sitemap-staging.md`
- `notes/launch/indexable-topic-ids.txt`
- `tools/build_launch_sitemap.py`
- `tools/apply_launch_indexing.sh` (no-op without `--apply-indexing`)
- `server/nginx/outlets/` (always-on map, plus launch-only files)
