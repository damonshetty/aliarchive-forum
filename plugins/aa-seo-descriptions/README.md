# Ali Archive search descriptions

Hand-written `<meta name="description">` (and the matching Open Graph and
Twitter description tags) for the 63 indexable pages: the homepage and the
62 approved topics in the sitemap.

## Why a plugin, not the theme

Googlebot is served Discourse’s crawler layout (`x-discourse-crawler-view:
true`). Topic descriptions there come from the first-post excerpt, which is
why some live tags currently start with “Graphic: Ali Archive original
design (text only). No photo used.”

A theme script cannot change those server-rendered tags reliably. Discourse
provides an official plugin hook, `register_modifier(:meta_data_content)`,
used by both `description_content` (`<meta name="description">`) and
`crawlable_meta_data` (`og:description`, `twitter:description`). This plugin
uses that hook. It does not change indexing, robots, or nginx.

## Files

- `data/descriptions.json` — mapping of homepage and topic id to description
  (about 140–160 characters). Facts were taken from the live page content.
- `lib/aa_seo_descriptions.rb` — URL lookup and a fallback that strips the
  leading Graphic credit line when a page has no mapping.
- `plugin.rb` — registers the modifier.
- `test/resolver_test.rb` — offline tests (no live site, no Discourse).

```bash
ruby plugins/aa-seo-descriptions/test/resolver_test.rb
```

## Deploy (not done in this PR)

Installing the plugin needs a container rebuild, not a theme zip.

1. Take the usual backups first (see below). Do not rebuild until those
   copies are on the server, the box and the PC.
2. Copy this folder to the server as
   `/var/discourse/shared/standalone/aa-seo-descriptions`.
3. Confirm `server/app.yml.template` (and the live `app.yml` rendered from
   it) includes the `after_code` copy of `/shared/aa-seo-descriptions` into
   `$home/plugins`.
4. Rebuild: `/var/discourse/launcher rebuild app`.
5. Check a crawler/Googlebot request to the homepage and to topics 107, 105,
   106 and 40 for the new meta description. Run `verify_live.py` and
   `ops-checks/nav_check.mjs`. Do not change DNS.

## Backup and rollback (when this is approved to go live)

Follow the usual pattern. Do not skip the off-server copies.

1. Full Discourse backup (official `.tar.gz`, including uploads). Record the
   SHA-256. Copy the file to the server, to `/workspace/aliarchive/backups`
   on the box, and to `C:\Users\damon\Documents\Ali-Archive` on PC
   DamonErazer.
2. Theme export of theme 2, even though this change is a plugin, so a mixed
   rollback stays possible. Keep the zip with the backup.
3. A rollback tar of the pre-change plugin state (or a note that the plugin
   was not yet installed) plus the current `app.yml`.
4. To roll back: remove
   `/var/discourse/shared/standalone/aa-seo-descriptions` (and the plugin
   under `$home/plugins` if the container is still up), leave or revert the
   `app.yml` hook, and rebuild. If the rebuild is unsafe, restore the full
   Discourse backup onto a rebuilt container and redeploy the theme from the
   export.
