#!/usr/bin/env python3
"""Build the launch sitemap and the launch-only nginx whitelist map.

This is prep only. It does not change robots, site settings, or the live
nginx config. To install and flip indexing, use tools/apply_launch_indexing.sh
after the owner has reviewed the set and the hostname is aliarchive.org.

Usage:
  python3 tools/build_launch_sitemap.py
  python3 tools/build_launch_sitemap.py --host https://aliarchive.org --source-base https://aliarchive.org
  python3 tools/build_launch_sitemap.py --lastmod-json notes/launch/sitemap-lastmod.json
"""
from __future__ import annotations

import argparse, datetime, json, re, sys, urllib.request
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
IDS_PATH = ROOT / "notes/launch/indexable-topic-ids.txt"
SITEMAP_DIR = ROOT / "server/sitemap"
MAP_PATH = ROOT / "server/nginx/outlets/before-server/11-x-robots-launch-map.conf"
SITEMAP_NGINX = ROOT / "server/nginx/outlets/server/10-launch-sitemap.conf"
HEADER_LAUNCH = ROOT / "server/nginx/outlets/discourse/10-x-robots-header.launch.conf"
UA = "AliArchiveLaunchSitemap/1.0 (prep; not a crawler indexer)"


def load_ids(path: Path):
    """Return (topic_rows, extra_paths).

    topic_rows: list of (int id, group)
    extra_paths: list of (path, group), e.g. ("/", "homepage")
    """
    rows = []
    extras = []
    for line in path.read_text().splitlines():
        line = line.split("#", 1)[0].strip()
        if not line:
            continue
        parts = line.split()
        if len(parts) != 2:
            raise ValueError("bad indexable line: %r" % line)
        key, group = parts
        if key.startswith("/"):
            extras.append((key, group))
        else:
            rows.append((int(key), group))
    return rows, extras


def get_json(base: str, path: str):
    req = urllib.request.Request(
        base.rstrip("/") + path,
        headers={"User-Agent": UA, "Accept": "application/json"},
    )
    with urllib.request.urlopen(req, timeout=30) as r:
        return json.load(r)


def first_regular_post(data: dict):
    posts = (data.get("post_stream") or {}).get("posts") or []
    for post in posts:
        if post.get("post_type") == 1 or post.get("post_number") == 1:
            return post
    return posts[0] if posts else {}


def lastmod_from_topic(data: dict):
    """Last significant visible-content date for a topic.

    Discourse last_posted_at is when a post was created in the topic, not
    when the opening post was edited, so it is the wrong lastmod for these
    mostly single-post pages.

    The public topic JSON does not include last_version_at or revision
    history. Use the first regular post's updated_at, except when the only
    recorded bump is an ownership transfer (version 1 and edit_reason
    "Ownership transferred"), in which case keep created_at. For exact
    revision timestamps, pass --lastmod-json from a database revision query.
    """
    first = first_regular_post(data)
    created = first.get("created_at") or data.get("created_at") or data.get("last_posted_at") or ""
    updated = first.get("updated_at") or ""
    reason = (first.get("edit_reason") or "").strip()
    try:
        version = int(first.get("version") or 1)
    except (TypeError, ValueError):
        version = 1
    if updated and not (reason == "Ownership transferred" and version == 1):
        return updated
    return created


def topic_meta(base: str, tid: int):
    data = get_json(base, f"/t/{tid}.json")
    slug = data.get("slug") or str(tid)
    return {
        "id": tid,
        "slug": slug,
        "title": data.get("title") or "",
        "lastmod": lastmod_from_topic(data),
        "visible": data.get("visible", False),
        "archived": data.get("archived", False),
        "visible_ok": bool(data.get("visible")) and not data.get("archetype") == "private_message",
    }


def load_lastmod_overrides(path: Path):
    """Map of loc and topic id to lastmod from a decisions JSON file."""
    data = json.loads(path.read_text())
    by_loc = {}
    by_id = {}
    homepage = data.get("homepage_lastmod") or ""
    for row in data.get("urls") or []:
        loc = row.get("loc") or ""
        lastmod = row.get("lastmod") or row.get("new_lastmod") or ""
        if loc and lastmod:
            by_loc[loc] = lastmod
        if row.get("id") is not None and lastmod:
            by_id[int(row["id"])] = lastmod
        if loc.rstrip("/") == "https://aliarchive.org" and lastmod:
            homepage = lastmod
    return {
        "by_loc": by_loc,
        "by_id": by_id,
        "homepage": homepage,
        "index": data.get("index_lastmod") or "",
    }


def write_urlset(path: Path, host: str, metas: list[dict]):
    lines = [
        '<?xml version="1.0" encoding="UTF-8"?>',
        '<urlset xmlns="http://www.sitemaps.org/schemas/sitemap/0.9">',
    ]
    host = host.rstrip("/")
    for m in metas:
        loc = m.get("loc") or f"{host}/t/{m['slug']}/{m['id']}"
        lines.append("  <url>")
        lines.append(f"    <loc>{loc}</loc>")
        if m.get("lastmod"):
            lines.append(f"    <lastmod>{m['lastmod']}</lastmod>")
        lines.append("  </url>")
    lines.append("</urlset>")
    lines.append("")
    path.write_text("\n".join(lines))


def write_index(path: Path, host: str, child: str, lastmod: str):
    host = host.rstrip("/")
    body = f"""<?xml version="1.0" encoding="UTF-8"?>
<sitemapindex xmlns="http://www.sitemaps.org/schemas/sitemap/0.9">
  <sitemap>
    <loc>{host}/{child}</loc>
    <lastmod>{lastmod}</lastmod>
  </sitemap>
</sitemapindex>
"""
    path.write_text(body)


def write_launch_map(path: Path, ids: list[int]):
    id_lines = "\n".join(f"    {i} 1;" for i in ids)
    body = f"""# LAUNCH ONLY. Generated by tools/build_launch_sitemap.py.
# Do not copy this into the running preview container, and do not add it
# to app.yml, while the hostname is still the sslip.io preview or while
# allow_index_in_robots_txt is being left false.
#
# When installed (see tools/apply_launch_indexing.sh):
# - print, ?page=, /raw/, .json, /u/, /tags, /tag/ and 404s stay noindex
#   via the always-on 10-x-robots-map.conf
# - only the launch topic IDs (and the homepage) are left indexable
# - every other URL, including off-wave topics, /latest and /c/, is noindex
# Unlisting topics is deliberately not used: it would hide them from users.

map $uri $aa_topic_id {{
    default "";
    ~^/t/[^/]+/([0-9]+)(?:/|$) $1;
    ~^/t/([0-9]+)(?:\\.json)?$ $1;
}}

map $aa_topic_id $aa_topic_allowed {{
    default 0;
    "" 0;
{id_lines}
}}

# $aa_x_robots_tag|$uri|$aa_topic_allowed
map "$aa_x_robots_tag|$uri|$aa_topic_allowed" $aa_robots_final {{
    default "noindex, nofollow";
    ~^noindex "noindex, nofollow";
    "|/|0" "";  # key is tag|uri|allowed; homepage has no topic id
    ~^\\|/t/[^|]*\\|1$ "";
}}
"""
    path.write_text(body)


def write_sitemap_nginx(path: Path):
    path.write_text(
        """# LAUNCH ONLY. Serves the trimmed sitemap so Discourse's full-topic
# sitemap_1.xml is not advertised. Generated alongside the sitemap files.
# Files live on the /shared volume at /shared/aa-sitemap/.
location = /sitemap.xml {
    alias /shared/aa-sitemap/sitemap.xml;
    default_type application/xml;
    add_header X-Robots-Tag "noindex, nofollow" always;
    add_header Cache-Control "public, max-age=3600" always;
}
location = /sitemap_1.xml {
    alias /shared/aa-sitemap/sitemap_1.xml;
    default_type application/xml;
    add_header X-Robots-Tag "noindex, nofollow" always;
    add_header Cache-Control "public, max-age=3600" always;
}
location = /sitemap_recent.xml {
    alias /shared/aa-sitemap/sitemap_1.xml;
    default_type application/xml;
    add_header X-Robots-Tag "noindex, nofollow" always;
    add_header Cache-Control "public, max-age=3600" always;
}
"""
    )


def write_launch_header(path: Path):
    path.write_text(
        """# LAUNCH ONLY. Same outlet as 10-x-robots-header.conf, but uses the
# launch combined variable so off-wave topics stay noindex after
# allow_index_in_robots_txt is turned on.
add_header X-Robots-Tag $aa_robots_final always;
"""
    )


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--host", default="https://aliarchive.org", help="canonical host written into <loc>")
    ap.add_argument(
        "--source-base",
        default="https://aliarchive.org",
        help="live site used only to read slugs and lastmod (GET, no writes)",
    )
    ap.add_argument("--offline", action="store_true", help="do not fetch slugs; use /t/<id> placeholders")
    ap.add_argument(
        "--lastmod-json",
        help="optional JSON of decided lastmod values (loc/id -> lastmod). Overrides fetched dates.",
    )
    ap.add_argument(
        "--homepage-lastmod",
        help="lastmod for the homepage when it is included (ISO 8601, UTC). Ignored if --lastmod-json sets it.",
    )
    args = ap.parse_args()
    overrides = load_lastmod_overrides(Path(args.lastmod_json)) if args.lastmod_json else None

    rows, extras = load_ids(IDS_PATH)
    ids = [i for i, _ in rows]
    metas = []
    if args.offline:
        for tid, group in rows:
            metas.append({"id": tid, "slug": str(tid), "title": "", "lastmod": "", "group": group, "visible_ok": True})
    else:
        errors = []
        for tid, group in rows:
            try:
                meta = topic_meta(args.source_base, tid)
                meta["group"] = group
                metas.append(meta)
                if not meta["visible_ok"]:
                    errors.append(f"t/{tid} is not publicly visible")
            except Exception as e:
                errors.append(f"t/{tid}: {type(e).__name__}: {e}")
        if errors:
            print("ERRORS fetching topic metadata:", file=sys.stderr)
            for e in errors:
                print(" ", e, file=sys.stderr)
            sys.exit(1)

    if overrides:
        for meta in metas:
            loc = meta.get("loc") or f"{args.host.rstrip('/')}/t/{meta['slug']}/{meta['id']}"
            last = overrides["by_loc"].get(loc) or overrides["by_id"].get(meta["id"])
            if last:
                meta["lastmod"] = last

    host = args.host.rstrip("/")
    homepage_lastmod = ""
    if overrides and overrides.get("homepage"):
        homepage_lastmod = overrides["homepage"]
    elif args.homepage_lastmod:
        homepage_lastmod = args.homepage_lastmod
    for path, group in extras:
        loc = host + "/" if path == "/" else host + path
        last = homepage_lastmod if path == "/" else ""
        if overrides:
            last = overrides["by_loc"].get(loc, last)
        metas.append({
            "id": None,
            "slug": "",
            "title": "Homepage" if path == "/" else path,
            "lastmod": last,
            "group": group,
            "visible_ok": True,
            "loc": loc,
            "path": path,
        })

    SITEMAP_DIR.mkdir(parents=True, exist_ok=True)
    now = datetime.datetime.now(datetime.timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ")
    lastmod = max((m.get("lastmod") or "" for m in metas), default=now) or now
    write_urlset(SITEMAP_DIR / "sitemap_1.xml", args.host, metas)
    write_index(SITEMAP_DIR / "sitemap.xml", args.host, "sitemap_1.xml", lastmod)
    # manifest for the apply script and for review
    manifest = {
        "host": args.host,
        "generated_at": now,
        "source_base": None if args.offline else args.source_base,
        "counts": {
            "total": len(metas),
            "editorial": sum(1 for _, g in rows if g == "editorial"),
            "legal": sum(1 for _, g in rows if g == "legal"),
            "trust": sum(1 for _, g in rows if g == "trust"),
            "homepage": sum(1 for _, g in extras if g == "homepage"),
        },
        "topics": [
            {
                "id": m["id"],
                "group": m.get("group"),
                "slug": m.get("slug"),
                "title": m.get("title"),
                "lastmod": m.get("lastmod"),
                "loc": m.get("loc") or f"{args.host.rstrip('/')}/t/{m['slug']}/{m['id']}",
            }
            for m in metas
        ],
    }
    (SITEMAP_DIR / "manifest.json").write_text(json.dumps(manifest, indent=2) + "\n")
    write_launch_map(MAP_PATH, ids)
    write_sitemap_nginx(SITEMAP_NGINX)
    write_launch_header(HEADER_LAUNCH)
    print(f"wrote {len(metas)} URLs to {SITEMAP_DIR}/sitemap_1.xml")
    if extras:
        print("includes extra paths:", ", ".join("%s (%s)" % (path, group) for path, group in extras))
    print(f"wrote {MAP_PATH.relative_to(ROOT)}")
    print(f"counts: {manifest['counts']}")
    rec = [m for m in metas if m.get("group") == "trust"]
    if rec:
        print("includes trust:", ", ".join("/t/%s %s" % (m["id"], m.get("title") or "") for m in rec))


if __name__ == "__main__":
    main()
