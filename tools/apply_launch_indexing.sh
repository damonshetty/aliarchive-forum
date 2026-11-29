#!/bin/bash
# LAUNCH ONLY. Do not run on the preview host.
#
# After the owner has reviewed the topic list and DNS has been cut over to
# aliarchive.org, this script:
#   1. rebuilds the trimmed sitemap and launch nginx snippets
#   2. installs them on the server (sitemap override + topic whitelist)
#   3. reloads nginx
#   4. turns on allow_index_in_robots_txt
#   5. prints the setting so the runbook checks can be run
#
# It refuses to run if the live hostname is still the sslip.io preview.
# It is a no-op without --apply-indexing.
#
# Usage (launch day, after the runbook hostname/rebuild step):
#   ./tools/apply_launch_indexing.sh --apply-indexing
#
# Do not pass --force unless you are deliberately testing against a
# non-aliarchive.org hostname (not for the preview go-live).
set -euo pipefail

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
SSH_KEY="${SSH_KEY:-$ROOT/ssh/id_ed25519}"
SSH_HOST="${SSH_HOST:?set SSH_HOST to user@server (see the local private notes)}"
APPLY=0
FORCE=0

for arg in "$@"; do
  case "$arg" in
    --apply-indexing) APPLY=1 ;;
    --force) FORCE=1 ;;
    -h|--help)
      sed -n '2,22p' "$0"
      exit 0
      ;;
    *)
      echo "unknown argument: $arg" >&2
      exit 2
      ;;
  esac
done

if [ "$APPLY" -ne 1 ]; then
  echo "Refusing to run: pass --apply-indexing on launch day, after the owner's review."
  echo "This script is intentionally a no-op without that flag."
  exit 1
fi

ssh_cmd() {
  ssh -i "$SSH_KEY" -o IdentitiesOnly=yes -o StrictHostKeyChecking=accept-new "$SSH_HOST" "$@"
}

LIVE_HOST="$(ssh_cmd 'sudo grep -E "^[[:space:]]*DISCOURSE_HOSTNAME:" /var/discourse/containers/app.yml' | head -1 | sed -E 's/^[^:]*:[[:space:]]*//; s/#.*$//; s/["[:space:]]//g')"

echo "Live DISCOURSE_HOSTNAME=$LIVE_HOST"

if [ "$LIVE_HOST" != "aliarchive.org" ]; then
  if [ "$FORCE" -eq 1 ]; then
    echo "WARNING: hostname is not aliarchive.org; continuing because --force was passed."
  else
    echo "Refusing to flip indexing: hostname is '$LIVE_HOST', expected aliarchive.org."
    echo "Finish the app.yml hostname change and rebuild first (see notes/launch/runbook.md)."
    exit 1
  fi
fi

echo "Building sitemap and launch nginx snippets..."
python3 "$ROOT/tools/build_launch_sitemap.py" --host "https://${LIVE_HOST}" --source-base "https://${LIVE_HOST}"

echo "Copying files to the server..."
ssh_cmd 'mkdir -p /tmp/aa-sitemap-files'
scp -i "$SSH_KEY" -o IdentitiesOnly=yes -o StrictHostKeyChecking=accept-new \
  "$ROOT/server/sitemap/sitemap.xml" \
  "$ROOT/server/sitemap/sitemap_1.xml" \
  "$ROOT/server/nginx/outlets/before-server/11-x-robots-launch-map.conf" \
  "$ROOT/server/nginx/outlets/server/10-launch-sitemap.conf" \
  "$ROOT/server/nginx/outlets/discourse/10-x-robots-header.launch.conf" \
  "$SSH_HOST:/tmp/aa-sitemap-files/"

echo "Installing sitemap and nginx snippets, then reloading nginx..."
ssh_cmd 'set -e
  sudo mkdir -p /var/discourse/shared/standalone/aa-sitemap
  sudo cp /tmp/aa-sitemap-files/sitemap.xml /tmp/aa-sitemap-files/sitemap_1.xml /var/discourse/shared/standalone/aa-sitemap/
  sudo docker cp /tmp/aa-sitemap-files/11-x-robots-launch-map.conf app:/etc/nginx/conf.d/outlets/before-server/11-x-robots-launch-map.conf
  sudo docker cp /tmp/aa-sitemap-files/10-launch-sitemap.conf app:/etc/nginx/conf.d/outlets/server/10-launch-sitemap.conf
  sudo docker cp /tmp/aa-sitemap-files/10-x-robots-header.launch.conf app:/etc/nginx/conf.d/outlets/discourse/10-x-robots-header.conf
  sudo docker exec app nginx -t
  sudo docker exec app nginx -s reload
  rm -rf /tmp/aa-sitemap-files
'

echo "Turning on allow_index_in_robots_txt..."
ssh_cmd "sudo docker exec -i app bash -c 'cat > /tmp/aa-flip-index.rb && cd /var/www/discourse && su discourse -c \"bundle exec rails r /tmp/aa-flip-index.rb\"; rm -f /tmp/aa-flip-index.rb'" << 'RUBY'
if SiteSetting.allow_index_in_robots_txt
  puts "allow_index_in_robots_txt was already true"
else
  SiteSetting.allow_index_in_robots_txt = true
  puts "allow_index_in_robots_txt set to true"
end
puts "enable_sitemap=#{SiteSetting.enable_sitemap}"
RUBY

echo
echo "Indexing step finished. Next: the post-launch checks in notes/launch/runbook.md."
echo "Also persist the launch nginx files in /var/discourse/containers/app.yml run hooks"
echo "so a later rebuild does not drop them (the runbook has this)."
