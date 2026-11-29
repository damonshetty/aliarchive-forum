#!/usr/bin/env bash
# CI version of the restore drill. Real backups are never in git or CI, so this
# restores a SYNTHETIC fixture backup into a throwaway Postgres and runs the same
# count comparison the box drill uses. Needs: PGHOST/PGUSER/PGPASSWORD, psql, python3.
set -euo pipefail
HERE="$(cd "$(dirname "$0")" && pwd)"
OUT="$(mktemp -d)"; trap 'rm -rf "$OUT"' EXIT
BACKUP="$(python3 "$HERE/make_fixture.py" "$OUT")"
TABLES="topics posts users categories uploads themes tags"
EXPECTED="$(python3 "$HERE/dump_counts.py" "$BACKUP" $TABLES)"
echo "expected (from dump): $EXPECTED"
python3 - "$EXPECTED" "$OUT/expected.json" <<'PY'
import json, sys
parsed = json.loads(sys.argv[1]); truth = json.load(open(sys.argv[2]))
assert parsed["missing_tables"] == [], parsed
assert parsed["counts"] == truth, (parsed["counts"], truth)
print("parser matches fixture truth")
PY
psql -v ON_ERROR_STOP=1 -q -c "DROP DATABASE IF EXISTS aa_drill" -c "CREATE DATABASE aa_drill"
tar -xzf "$BACKUP" -C "$OUT" dump.sql.gz
gunzip -c "$OUT/dump.sql.gz" | psql -v ON_ERROR_STOP=1 -q aa_drill
RESTORED="{$(for t in $TABLES; do printf '"%s": %s, ' "$t" "$(psql -Atc "select count(*) from public.$t" aa_drill)"; done | sed 's/, $//')}"
echo "restored counts: $RESTORED"
python3 - "$EXPECTED" "$RESTORED" <<'PY'
import json, sys
exp = json.loads(sys.argv[1])["counts"]; got = json.loads(sys.argv[2])
bad = {k: (exp[k], got.get(k)) for k in exp if exp[k] != got.get(k)}
print("verdict:", "PASS" if not bad else f"FAIL {bad}")
sys.exit(1 if bad else 0)
PY
psql -q -c "DROP DATABASE aa_drill"
