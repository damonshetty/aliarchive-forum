#!/bin/bash
# Installs / updates the consent component on a Discourse over the admin API and attaches it to theme 2.
# Usage: ./install_component.sh <base_url> <keyfile> [measurement_id]
# Used ONLY on the throwaway test instance in this folder. For live, follow APPLY-LIVE.md.
set -euo pipefail
cd "$(dirname "$0")"
B="$1"; K=$(cat "$2"); ID="${3:-}"
H=(-H "Api-Key: $K" -H "Api-Username: ga4admin")
rm -f /tmp/aa-ga4.zip; (cd component && python3 -c "import shutil;shutil.make_archive('/tmp/aa-ga4','zip','.')")
EXIST=$(curl -s "${H[@]}" "$B/admin/customize/themes.json" | python3 -c "
import json,sys
print(next((t['id'] for t in json.load(sys.stdin)['themes'] if t['name']=='Ali Archive Analytics Consent'),''))")
EXTRA=(); [ -n "$EXIST" ] && EXTRA=(-F "theme_id=$EXIST")
R=$(curl -s "${H[@]}" -F "theme=@/tmp/aa-ga4.zip;type=application/zip" -F "components=true" "${EXTRA[@]}" "$B/admin/themes/import.json")
CID=$(echo "$R" | python3 -c "import json,sys;print(json.load(sys.stdin)['theme']['id'])")
echo "component id=$CID"
# attach to the default theme (id 2) keeping the existing children
CH=$(curl -s "${H[@]}" "$B/admin/themes/2.json" | python3 -c "
import json,sys;t=json.load(sys.stdin)['theme'];ids=[c['id'] for c in t['child_themes']]
ids.append($CID) if $CID not in ids else None;print(','.join(map(str,ids)))")
curl -s -X PUT "${H[@]}" -H 'Content-Type: application/json' -d "{\"theme\":{\"child_theme_ids\":[${CH}]}}" "$B/admin/themes/2.json" -o /dev/null -w "attach http=%{http_code}\n"
if [ -n "$ID" ]; then
  curl -s -X PUT "${H[@]}" -H 'Content-Type: application/json' -d "{\"name\":\"measurement_id\",\"value\":\"$ID\"}" "$B/admin/themes/$CID/setting.json" -o /dev/null -w "setting http=%{http_code}\n"
fi
