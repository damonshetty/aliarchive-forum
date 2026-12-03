# Sitemap and staged indexing (do not run yet)

The owner's 16 Nov default: lift noindex later, and only on the 54 wave-1
topics plus the legal pages, after his review. This document is the
ready-to-run launch step. It must not be executed while the preview
hostname is still `SERVER_IP_DASHED.sslip.io`, and it must not be executed
before that review.

Unlisting topics is not used. Unlisting would hide them from the
forum itself. Off-wave topics stay listed and readable; they just
keep `X-Robots-Tag: noindex, nofollow` and stay out of the sitemap.

## What becomes indexable

The ID list lives in `notes/launch/indexable-topic-ids.txt`.

| Set | Count | Source |
|---|---|---|
| editorial-core (wave-1) | 54 | Pre-launch audit, 14 Nov 2026 |
| legal | 7 | `/t/15`–`/t/21` |
| trust (`/t/115`) | 1 | How we check our facts. Approved for the first wave on 16 Nov. |
| homepage `/` | 1 | Approved for the first wave on 16 Nov. In the launch nginx allow-list and in the trimmed sitemap. |
| everything else | — | Stays `noindex, nofollow` (`/latest`, `/top`, `/c/…`, `/u/`, `/tags`, `/t/.../print`, `?page=`, `/raw/`, `.json`, 404s, and every topic not in the list). |

Rebuild the artefacts after any edit to the ID file:

```bash
python3 tools/build_launch_sitemap.py
```

That writes (and is safe to re-run now; it only writes to the repo):

`lastmod` on each topic is the last significant edit of the visible page
(the opening post body or title), not Discourse `last_posted_at`, which
does not move when a post is edited. The homepage lastmod is the last
edit of the visible homepage introduction. A precise date map lives in
`notes/launch/sitemap-lastmod.json` and can be passed as
`--lastmod-json notes/launch/sitemap-lastmod.json`. Update that file (or
omit the flag and let the script read post `updated_at` from the live
site) after a later content edit.


- `server/sitemap/sitemap.xml` and `sitemap_1.xml` — canonical host
  `https://aliarchive.org`, 62 topic URLs plus the homepage
- `server/sitemap/manifest.json` — ids, slugs, titles, lastmod
- `server/nginx/outlets/before-server/11-x-robots-launch-map.conf`
- `server/nginx/outlets/server/10-launch-sitemap.conf`
- `server/nginx/outlets/discourse/10-x-robots-header.launch.conf`

## Why a custom sitemap plus an nginx map

Discourse's own sitemap (`enable_sitemap` is already true) includes
every public listed topic. There is no site setting that limits the
sitemap to a list of ids, and turning on
`allow_index_in_robots_txt` would also drop Discourse's site-wide
`X-Robots-Tag: noindex, nofollow`.

At launch we therefore:

1. Keep the always-on nginx map (print, `?page=`, `/raw/`, `.json`,
   `/u/`, `/tags`, `/tag/`, 404s).
2. Install the launch map, which leaves only the listed topic URLs
   and the homepage without a noindex tag, and noindexes the rest.
3. Serve our trimmed files at `/sitemap.xml`, `/sitemap_1.xml` and
   `/sitemap_recent.xml` so crawlers never see the full Discourse
   sitemap.
4. Only then set `allow_index_in_robots_txt` to true.

`robots.txt` is left to Discourse. After the setting is flipped it
will allow crawling (needed so Google can see the tags and the
sitemap). We still do not add a Googlebot `Disallow` for the rest of
the site.

## How to run it (launch day only)

Follow `runbook.md` up to and including the hostname change, Let's
Encrypt, and the sslip.io redirect. Then, after the owner has reviewed
the ID list:

```bash
# this is a no-op and will refuse without the flag
./tools/apply_launch_indexing.sh

# launch day, hostname must already be aliarchive.org:
./tools/apply_launch_indexing.sh --apply-indexing
```

The apply script will refuse if `DISCOURSE_HOSTNAME` is still the
preview `sslip.io` name (or anything other than `aliarchive.org`).
Do not pass `--force` for go-live.

After it succeeds, persist the three launch nginx files in
`/var/discourse/containers/app.yml` `run:` hooks (same pattern as
`10-x-robots-map.conf`) so a later `launcher rebuild` does not drop
them. The runbook has this as an explicit step.

## Rollback of this step only

If indexing must be switched off again, in the Rails console:

```ruby
SiteSetting.allow_index_in_robots_txt = false
```

The site-wide Discourse noindex header comes back immediately. The
trimmed sitemap can stay in place; it does no harm while the whole
site is noindex.

## Checks after the flip (full GET, normal browser UA)

- A wave-1 topic (for example `/t/40`) and a legal page (for example
  `/t/19`): **no** `X-Robots-Tag: noindex`.
- An off-wave topic (for example a quiz that was Improve-first),
  `/latest`, `/t/40/print`, `/latest?page=2`, `/u/AliArchive`,
  `/tags`, and a 404: `X-Robots-Tag: noindex, nofollow`.
- `/sitemap_1.xml` contains only the IDs and paths in
  `indexable-topic-ids.txt` (62 topic URLs including `/t/115`, plus
  the homepage).
- `/sitemap.xml` points at `/sitemap_1.xml` on `https://aliarchive.org`.
