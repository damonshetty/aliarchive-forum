# Full restore test — 27 Nov 2026 (box only)

**Result: PASS.** The fresh pre-launch backup restores cleanly into a
matching Discourse build, and the restored forum matches live exactly.

Approved by the owner (27 Nov 2026, "We can get that live today"; full
restore test on the box only, no Hetzner throwaway server).

## Backup tested

| | |
|---|---|
| File | `backups/ali-archive-2026-11-27-173215-v2026-11-0-latest-1-20261113163304.tar.gz` |
| Created | 27 Nov 2026 17:32 GMT on the live server (`discourse backup`, with uploads, took ~15 s) |
| Size | 47,267,917 bytes |
| SHA-256 | `711836336a25c76f6511eeed83d313e6f9cb3d57f004ff0da6d897df6cee5753` (box copy matches server copy) |
| Contents | `dump.sql.gz` + `uploads/` |

Server rotation (keep 5) dropped `ali-archive-2026-11-16-130036-...`;
the box still has that file. The box also now holds the 25 Nov
server-only backup (`ali-archive-2026-11-25-033848-...`, SHA-256
`b352459714a456cb9ed7c11585973af2f2af4118e23553764f64277d450394c1`).
The 18 Nov backup hash was also re-verified (`dc672459…ecc40`, OK).

## Test environment

- Box Docker, official `discourse_docker` launcher, minimal standalone
  config (postgres + redis + web, no SSL), bound to `127.0.0.1:8088` only.
- Same as live: Discourse commit `452a0dadea56cb3092a2fb25b2db422adf6e45d5`
  (2026.11.0-latest.1), base image `discourse/base:2.0.20261117-0016`.
- Email: SMTP pointed at a dead local port, and `disable_emails=yes` set
  straight after the restore. 0 emails logged or attempted.
- Torn down afterwards (container, images, data volumes deleted).

## Pass criteria and results

| Check | Result |
|---|---|
| `discourse restore` exits 0 with `[SUCCESS]` | PASS |
| Counts match live (taken right after the backup) | PASS (table below) |
| Every post's raw text matches live (131/131) | PASS. 69 posts differ only because the restorer rewrites the old base URL to the new host, which is expected. |
| `aa_admin` (admin) and `AliArchive` exist and are active | PASS |
| Topic `/t/how-we-check-our-facts/115` renders over HTTP (200, correct title, owner AliArchive) | PASS |
| `/`, `/latest.json`, `/categories.json` return 200 | PASS |
| All 161 uploads served (HTTP 200, correct type) | PASS (161/161) |
| Themes: Ali Archive (default, id 2), Topic List Thumbnails, Legal Footer present and linked as on live | PASS |
| Settings kept: must_approve_users=true, allow_index_in_robots_txt=false, enforce_second_factor=staff, chat on, title "Ali Archive" | PASS |
| `X-Robots-Tag: noindex, nofollow` and `robots.txt` identical to live | PASS |

## Counts

| Item | Live (27 Nov, 17:33 GMT) | Restored |
|---|---|---|
| Topics (all / regular) | 116 / 115 | 116 / 115 |
| Posts | 131 | 131 |
| Users (all / real) | 4 / 2 | 4 / 2 |
| Categories | 13 | 13 |
| Uploads | 161 | 161 |
| Themes | 5 | 5 |

## Recovery time

- Build a matching Discourse image: ~2 min (118 s on the box, plus ~1 min to pull the base image).
- Restore the backup: 27 s.
- Realistic recovery on a fresh server: about 15–30 minutes, including
  installing Docker, setup, DNS and the certificate. Posts rebake in the
  background afterwards.

## Notes

- After a restore onto a new host, set `disable_emails` back to what it
  was. Live currently has `non-staff`. Then check the base URL before
  sending any mail.
- A restore keeps the backup's site settings, so the noindex state comes
  back as it was when the backup was taken.
