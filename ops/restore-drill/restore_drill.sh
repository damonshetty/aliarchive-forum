#!/usr/bin/env bash
# Backup restore drill: restore the NEWEST Ali Archive backup into a throwaway
# Discourse container on the box, check it boots and that row counts match the
# backup's own dump, then wipe everything.
#
# Rules (from the 28 Nov 2026 review):
#   * throwaway container only, bound to 127.0.0.1, wiped after EVERY run (trap)
#   * restored data is never copied anywhere and never put in git
#   * the log holds counts and pass/fail only: no content, usernames or emails
#   * never talks to the live server; SMTP points at a dead local port
#
# Usage: ops/restore-drill/restore_drill.sh [backups-dir]
# Needs: docker (via sudo), git, python3, curl.  ~4 GB disk, ~2.5 GB RAM, ~6 min.
set -euo pipefail

HERE="$(cd "$(dirname "$0")" && pwd)"
REPO="$(cd "$HERE/../.." && pwd)"
BACKUPS="${1:-$REPO/backups}"
WORK="$HERE/work"                       # gitignored, deleted on exit
NAME="aa-restore-drill"
PORT="${DRILL_PORT:-18096}"
DD_COMMIT="${DD_COMMIT:-c89cce3546b724878d7ab158bbd9478cf0a7b507}"        # discourse_docker, same as live
DISCOURSE_COMMIT="${DISCOURSE_COMMIT:-452a0dadea56cb3092a2fb25b2db422adf6e45d5}" # 2026.11.0-latest.1, same as live
LOGDIR="$HERE/results"
STAMP="$(date +%Y-%m-%dT%H%M%S%z)"
LOG="$LOGDIR/drill-$STAMP.log"
TABLES="topics posts users categories uploads themes tags"
SUDO="${SUDO-sudo -n}"

mkdir -p "$LOGDIR"
log() { printf '%s %s\n' "$(date +%H:%M:%S)" "$*" | tee -a "$LOG"; }

cleanup() {
  set +e
  if [ -d "$WORK/dd" ]; then
    (cd "$WORK/dd" && $SUDO ./launcher destroy "$NAME" >/dev/null 2>&1)
  fi
  $SUDO docker rm -f "$NAME" >/dev/null 2>&1
  $SUDO docker rmi "local_discourse/$NAME" >/dev/null 2>&1
  $SUDO rm -rf "$WORK"
  log "cleanup: container, image and data removed (work dir exists: $([ -e "$WORK" ] && echo yes || echo no))"
}
trap cleanup EXIT

BACKUP="$(ls -1 "$BACKUPS"/ali-archive-*.tar.gz | sort | tail -n1)"
log "backup: $(basename "$BACKUP") ($(stat -c %s "$BACKUP") bytes)"
if [ -f "$BACKUP.sha256" ]; then
  want="$(awk '{print $1}' "$BACKUP.sha256")"; have="$(sha256sum "$BACKUP" | awk '{print $1}')"
  [ "$want" = "$have" ] && log "sha256: OK" || { log "sha256: MISMATCH"; exit 2; }
else
  log "sha256: no sidecar file, not checked"
fi

EXPECTED="$(python3 "$HERE/dump_counts.py" "$BACKUP" $TABLES)"
log "expected (from dump): $EXPECTED"

rm -rf "$WORK"; mkdir -p "$WORK/shared/backups/default"
git clone -q https://github.com/discourse/discourse_docker.git "$WORK/dd"
git -C "$WORK/dd" checkout -q "$DD_COMMIT"
cp "$BACKUP" "$WORK/shared/backups/default/"
sed -e "s#__PORT__#$PORT#" -e "s#__SHARED__#$WORK/shared#" -e "s#__VERSION__#$DISCOURSE_COMMIT#" \
  "$HERE/drill.yml.template" > "$WORK/dd/containers/$NAME.yml"

t0=$(date +%s)
log "bootstrap: start (Discourse $DISCOURSE_COMMIT)"
(cd "$WORK/dd" && $SUDO ./launcher bootstrap "$NAME" > "$WORK/bootstrap.out" 2>&1) \
  || { log "bootstrap: FAILED (output kept only until cleanup)"; tail -n 20 "$WORK/bootstrap.out" | grep -iE 'error|fail' | head -5 | tee -a "$LOG"; exit 3; }
(cd "$WORK/dd" && $SUDO ./launcher start "$NAME" > /dev/null 2>&1)
log "bootstrap: done in $(( $(date +%s) - t0 )) s"

for i in $(seq 1 60); do
  code=$(curl -s -o /dev/null -w '%{http_code}' "http://127.0.0.1:$PORT/srv/status" || true)
  [ "$code" = 200 ] && break; sleep 5
done
log "empty site /srv/status: $code"

t1=$(date +%s)
DX="$SUDO docker exec $NAME"
$DX bash -lc "cd /var/www/discourse && su discourse -c 'bundle exec rails r \"SiteSetting.disable_emails=%q(yes)\"'" >/dev/null 2>&1
$DX bash -lc "cd /var/www/discourse && su discourse -c 'bundle exec script/discourse enable_restore'" >/dev/null 2>&1
set +e
$DX bash -lc "cd /var/www/discourse && su discourse -c 'bundle exec script/discourse restore $(basename "$BACKUP")'" > "$WORK/restore.out" 2>&1
rc=$?
set -e
grep -q '\[SUCCESS\]' "$WORK/restore.out" && ok=yes || ok=no
log "restore: exit $rc, success marker: $ok, $(( $(date +%s) - t1 )) s"
$DX bash -lc "cd /var/www/discourse && su discourse -c 'bundle exec rails r \"SiteSetting.disable_emails=%q(yes)\"'" >/dev/null 2>&1 || true

for i in $(seq 1 60); do
  code=$(curl -s -o /dev/null -w '%{http_code}' "http://127.0.0.1:$PORT/srv/status" || true)
  [ "$code" = 200 ] && break; sleep 5
done
home=$(curl -s -o /dev/null -w '%{http_code}' -H 'Host: localhost' "http://127.0.0.1:$PORT/" || true)
latest=$(curl -s -o /dev/null -w '%{http_code}' "http://127.0.0.1:$PORT/latest.json" || true)
log "boot after restore: /srv/status $code, / $home, /latest.json $latest"

declare -A got
for t in $TABLES; do
  got[$t]=$($DX su postgres -c "psql discourse -Atc 'select count(*) from public.$t'" 2>/dev/null | tr -d '[:space:]')
done
RESTORED="{$(for t in $TABLES; do printf '"%s": %s, ' "$t" "${got[$t]:-null}"; done | sed 's/, $//')}"
log "restored counts: $RESTORED"

VERDICT=$(python3 - "$EXPECTED" "$RESTORED" "$rc" "$ok" "$code" "$latest" <<'PY'
import json, sys
exp = json.loads(sys.argv[1])["counts"]; got = json.loads(sys.argv[2])
rc, ok, status, latest = sys.argv[3:7]
bad = [f"{k}: dump {exp[k]} vs restored {got.get(k)}" for k in exp if exp[k] != got.get(k)]
checks = {"restore_exit_0": rc == "0", "success_marker": ok == "yes", "boots": status == "200",
          "latest_json_200": latest == "200", "counts_match": not bad}
print(("PASS" if all(checks.values()) else "FAIL") + " " + json.dumps(checks) + ("" if not bad else " mismatches=" + "; ".join(bad)))
PY
)
log "verdict: $VERDICT"
cp "$LOG" "$LOGDIR/latest.log"
[[ "$VERDICT" == PASS* ]]
