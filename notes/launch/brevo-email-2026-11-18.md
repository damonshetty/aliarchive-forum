# Brevo SMTP connected to the forum (18 November 2026)

- **Date:** 18 November 2026, about 11:33–11:38 GMT (Europe/London, UTC+0)
- **Approved work:** Take a Discourse backup, add Brevo SMTP settings to `app.yml`, restart the container, and send a test email to `<owner-personal-address>`.
- **Not done:** No DNS changes, no hostname cutover, no go-live, no spending, and no change to noindex. `DISCOURSE_HOSTNAME` remains `<server-ip-dashed>.sslip.io`.
- **Secrets:** The SMTP password is not recorded here. The one-time updater script was deleted from the server and from this box after it ran. `app.yml` is not in git.

## Backup

- Taken on the server with `sudo docker exec app discourse backup` (uploads included) at 11:33:41–11:33:52 GMT. Result: `[SUCCESS]`.
- File: `ali-archive-2026-11-18-113349-v2026-11-0-latest-1-20261113163304.tar.gz`
- Size: 41,897,817 bytes
- SHA-256: `dc672459e9ec38ad059f249660697d4c881fa7895ac49349491854814aeecc40` (matches the server copy)
- Stored on the server and at `/workspace/aliarchive/backups/` on this box. `gzip -t` was OK. The archive contains `dump.sql.gz` plus uploads (161 members).
- Discourse keep-5 rotation removed the 15 November 01:19 server copy when this backup was created. Later copies, including this one, remain on the box.
- Pre-change `app.yml` was copied on the server to `app.yml.bak-20261118113349`. SHA-256 `243eb70f541d7428757b866ad875ba1318009d6b45a36147192804734534b7e3`, identical to the live file before the edit (unchanged since the 17 November work).

## `app.yml` change

Only the SMTP env block was changed. The preview hostname was left alone.

| Setting | Value |
|---|---|
| `DISCOURSE_HOSTNAME` | `<server-ip-dashed>.sslip.io` (unchanged) |
| `DISCOURSE_SMTP_ADDRESS` | `smtp-relay.brevo.com` |
| `DISCOURSE_SMTP_PORT` | `587` (was commented out) |
| `DISCOURSE_SMTP_USER_NAME` | `<brevo-smtp-login>` |
| `DISCOURSE_SMTP_PASSWORD` | set, not recorded |
| `DISCOURSE_SMTP_ENABLE_START_TLS` | `true` (added) |
| `DISCOURSE_NOTIFICATION_EMAIL` | `noreply@aliarchive.org` (already set, unchanged) |

- New `app.yml` SHA-256: `4ab50420768a83cfe9219a057cbbfe9c3b3826de918f4600ddcd3a73c47d148c` (0600, root:root).
- The password was passed to a short server script on stdin and never printed. The script was then deleted.

## Restart and downtime

- Applied with `cd /var/discourse && sudo ./launcher destroy app && sudo ./launcher start app` (env picked up without a rebuild).
- Destroy started 11:35:18 GMT; the start command finished 11:35:28 GMT.
- HTTPS to `https://<server-ip-dashed>.sslip.io/` (full GET, browser user agent, pinned to `<server-ipv4>`) returned 502, then 503, then **200 at 11:35:56 GMT**.
- **Downtime: about 38 seconds.**
- After restart: `X-Robots-Tag: noindex, nofollow` still present. HSTS still on (`max-age=31536000`). Discourse version still `2026.11.0-latest.1`.
- Container env matches the new SMTP settings (password length checked, value not recorded).

## Counts

Measured with `Topic.unscoped.count` and the same for posts, users and categories, before the backup and again after the site was back:

| | Topics | Posts | Users | Categories |
|---|---|---|---|---|
| Rails, unscoped, before and after | 116 | 131 | 4 | 13 |
| Public `/about.json` after restart | 115 | 131 | 2 | — |

The unscoped topic and post counts were already 116 and 131 before this change (one topic is not in the public about.json count; two of the four users are not). Nothing in the database counts moved during the restart.

The site setting `notification_email` was already `noreply@aliarchive.org` and was left as is.

## Test email

The scoped content API key cannot call admin email routes, so the test was sent with Rails, the same way the admin UI does:

`TestMailer.send_test("<owner-personal-address>")` then `Email::Sender.new(message, :test_message).send`.

- Sent at 11:37:36 GMT.
- `EmailLog` id 1: to `<owner-personal-address>`, type `test_message`, `bounced` false.
- Brevo accepted it: SMTP response `250 2.0.0 OK: queued as <42aeddc8-2a1b-468e-bc50-de50122a9c04@<server-ip-dashed>.sslip.io>`.
- No skipped email log rows. `production_errors.log` was empty.
- The Message-ID host is the sslip preview hostname, which is expected until the launch-day hostname cutover. The From address is `noreply@aliarchive.org`.

Damon should look in Hotmail (including junk) for the test message from `noreply@aliarchive.org`.
