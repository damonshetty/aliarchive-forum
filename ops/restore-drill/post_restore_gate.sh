#!/usr/bin/env bash
# Sourced by restore_drill.sh. Returns 0 only when the post-restore Rails command succeeded AND printed 0 active webhooks.
# post_restore_gate <command exit code> <file holding the command's output>
post_restore_gate() {
  local rc="$1" out="$2" active
  [ "$rc" = 0 ] || return 1
  [ -f "$out" ] || return 1
  active="$(tail -n 1 "$out" | tr -d '[:space:]')"
  [ "$active" = "0" ]
}
