#!/bin/bash
# Usage: ./deploy_theme.sh <label>  — exports live theme 2 to backups, then uploads theme/ as update to theme 2
set -e; cd "$(dirname "$0")"; K=$(cat .apikey-theme); B=${ALIARCHIVE_BASE:?set ALIARCHIVE_BASE to the site URL}
curl -sf -o backups/theme/theme2-pre-$1.zip -H "Api-Key: $K" -H "Api-Username: aa_admin" $B/admin/customize/themes/2/export
rm -f /tmp/aa.zip; (cd theme && python3 -c "import shutil;shutil.make_archive(\"/tmp/aa\",\"zip\",\".\")")
curl -s -H "Api-Key: $K" -H "Api-Username: aa_admin" -F "theme=@/tmp/aa.zip;type=application/zip" -F theme_id=2 $B/admin/themes/import.json | head -c 300; echo
