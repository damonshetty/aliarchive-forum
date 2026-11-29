#!/usr/bin/env bash
# Proves the post-restore gate fails closed. No Docker, no data. Run in CI.
set -u
HERE="$(cd "$(dirname "$0")" && pwd)"
. "$HERE/post_restore_gate.sh"
T="$(mktemp -d)"; trap 'rm -rf "$T"' EXIT
fail=0
expect() { # name, expected (0 = gate passes, 1 = gate fails), rc, output
  printf '%b' "$4" > "$T/out"
  post_restore_gate "$3" "$T/out"; got=$?
  if [ "$got" = "$2" ]; then echo "ok   $1"; else echo "FAIL $1 (gate returned $got, wanted $2)"; fail=1; fi
}
expect "zero webhooks, command ok"            0 0 "noise\n0\n"
expect "one active webhook"                   1 0 "noise\n1\n"
expect "twelve active webhooks"               1 0 "noise\n12\n"
expect "command failed, output says 0"        1 1 "0\n"
expect "command ok but no number printed"     1 0 "rails error: boom\n"
expect "empty output"                         1 0 ""
expect "question mark"                        1 0 "?\n"
post_restore_gate 0 "$T/does-not-exist"; [ "$?" = 1 ] && echo "ok   missing file" || { echo "FAIL missing file"; fail=1; }
grep -n '|| true' "$HERE/restore_drill.sh" | grep -i 'postrestore' && { echo "FAIL: '|| true' is back on the post-restore command"; fail=1; }
exit $fail
