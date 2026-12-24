#!/usr/bin/env bash
# Keeps the GDD acceptance criteria and the tests in sync. Exit 1 on any mismatch.
#   - every GDD row (| AC-XXX-NN | ... | verified by |) needs a unique ID and a "test:", "script:" or "manual:" prefix
#   - every "test:" row needs at least one test tagged [Criterion("AC-XXX-NN")]
#   - every tagged test must point at a criterion that exists in the GDD
set -euo pipefail

cd "$(dirname "${BASH_SOURCE[0]}")/.."
GDD=docs/gdd/GDD.md
ID_PATTERN='AC-[A-Z]+-[0-9]+'

rows=$(awk -F'|' '$2 ~ /^ *AC-[A-Z]+-[0-9]+ *$/ { id=$2; gsub(/ /, "", id); how=$4; sub(/^ +/, "", how); print id "\t" how }' "$GDD")
listed_ids=$(printf '%s\n' "$rows" | cut -f1)
test_ids=$(printf '%s\n' "$rows" | awk -F'\t' '$2 ~ /^test:/ { print $1 }' | sort -u)
tagged_ids=$(grep -rhoE "\[Criterion\(\"$ID_PATTERN\"\)\]" tests --include='*.cs' | grep -oE "$ID_PATTERN" | sort -u || true)

failures=0
fail() { echo "FAIL: $1"; failures=$((failures + 1)); }

[ -n "$listed_ids" ] || fail "no acceptance criteria found in $GDD"
for id in $(printf '%s\n' "$listed_ids" | sort | uniq -d); do fail "$id is listed twice in the GDD"; done
for id in $(printf '%s\n' "$rows" | awk -F'\t' '$2 !~ /^(test|script|manual):/ { print $1 }'); do fail "$id: 'Verified by' must start with test:, script: or manual:"; done
for id in $(comm -23 <(printf '%s\n' "$test_ids") <(printf '%s\n' "$tagged_ids")); do fail "$id is marked 'test:' but no test has [Criterion(\"$id\")]"; done
for id in $(comm -13 <(printf '%s\n' "$listed_ids" | sort -u) <(printf '%s\n' "$tagged_ids")); do fail "a test is tagged $id but the GDD has no such criterion"; done

total=$(printf '%s\n' "$listed_ids" | sort -u | grep -c . || true)
[ "$failures" -eq 0 ] && echo "CRITERIA OK: $total criteria, $(printf '%s\n' "$test_ids" | grep -c . || true) verified by tests, $(printf '%s\n' "$tagged_ids" | grep -c . || true) tagged"
exit $((failures > 0))
