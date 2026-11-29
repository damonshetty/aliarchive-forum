#!/usr/bin/env bash
# Throwaway EMPTY Discourse on the box (no backup restored, no forum data) to prove the
# theme changes install and compile, then run the accessibility checks against it.
#   a11y/local-discourse.sh up      # bootstrap on 127.0.0.1:18097, create a local admin + API key, install themes
#   a11y/local-discourse.sh down    # destroy container, image, data and the local key
set -euo pipefail
HERE="$(cd "$(dirname "$0")" && pwd)"; REPO="$(cd "$HERE/.." && pwd)"
WORK="$HERE/work/local-discourse"; NAME="aa-a11y-test"; PORT=18097
SUDO="${SUDO-sudo -n}"
DD_COMMIT=c89cce3546b724878d7ab158bbd9478cf0a7b507; DISCOURSE_COMMIT=452a0dadea56cb3092a2fb25b2db422adf6e45d5
B="http://127.0.0.1:$PORT"
down() {
  [ -d "$WORK/dd" ] && (cd "$WORK/dd" && $SUDO ./launcher destroy "$NAME" >/dev/null 2>&1 || true)
  $SUDO docker rm -f "$NAME" >/dev/null 2>&1 || true
  $SUDO docker rmi "local_discourse/$NAME" >/dev/null 2>&1 || true
  $SUDO rm -rf "$WORK"; echo "down: removed"
}
if [ "${1:-}" = down ]; then down; exit 0; fi
rm -rf "$WORK"; mkdir -p "$WORK/shared"
git clone -q https://github.com/discourse/discourse_docker.git "$WORK/dd"; git -C "$WORK/dd" checkout -q $DD_COMMIT
sed -e "s#__PORT__#$PORT#" -e "s#__SHARED__#$WORK/shared#" -e "s#__VERSION__#$DISCOURSE_COMMIT#" \
  "$REPO/ops/restore-drill/drill.yml.template" > "$WORK/dd/containers/$NAME.yml" 2>/dev/null \
  || sed -e "s#__PORT__#$PORT#" -e "s#__SHARED__#$WORK/shared#" -e "s#__VERSION__#$DISCOURSE_COMMIT#" "$HERE/drill.yml.template" > "$WORK/dd/containers/$NAME.yml"
(cd "$WORK/dd" && $SUDO ./launcher bootstrap "$NAME" > "$WORK/bootstrap.out" 2>&1 && $SUDO ./launcher start "$NAME" >/dev/null 2>&1)
for i in $(seq 1 60); do [ "$(curl -s -o /dev/null -w '%{http_code}' $B/srv/status)" = 200 ] && break; sleep 5; done
# Local-only admin and API key. The key is written to work/ (gitignored) and deleted by `down`.
$SUDO docker exec "$NAME" bash -lc "cd /var/www/discourse && su discourse -c 'bundle exec rails r \"
SiteSetting.disable_emails = %q(yes); SiteSetting.title = %q(Ali Archive local test); SiteSetting.force_https = false
u = User.find_by(username: %q(local_admin)) || User.create!(username: %q(local_admin), email: %q(local_admin@example.invalid), password: SecureRandom.hex(24), active: true, approved: true, admin: true, trust_level: 4)
u.activate
k = ApiKey.create!(user: u, description: %q(local a11y test))
File.write(%q(/shared/key), k.key)
\"'" >/dev/null
$SUDO cat "$WORK/shared/key" > "$WORK/key"; $SUDO rm -f "$WORK/shared/key"; chmod 600 "$WORK/key"
echo "up: $B (admin API key in $WORK/key, local only)"
