#!/usr/bin/env bash
# Read-only: print merge order hints for open cursor/fnd-assurance-batch*-2916 PRs.
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
cd "$ROOT"

JSON_MODE=false
if [ "${1:-}" = "--json" ]; then
  JSON_MODE=true
fi

emit_json() {
  if ! command -v gh >/dev/null 2>&1; then
    printf '%s\n' '{"prs":[],"ghAvailable":false,"playbook":"docs/assurance/FND_ASSURANCE_AGENT_SLICES.md"}'
    return
  fi

  # PR smoke runs on CI without gh auth; fail-soft like the missing-gh branch.
  if ! gh pr list --state open --json number,title,headRefName,baseRefName \
    --jq '[.[] | select(.headRefName | test("^cursor/fnd-assurance-batch[0-9]+-2916$")) | {number, title, headRefName, baseRefName}] | {prs: ., ghAvailable: true, playbook: "docs/assurance/FND_ASSURANCE_AGENT_SLICES.md"}'; then
    printf '%s\n' '{"prs":[],"ghAvailable":false,"playbook":"docs/assurance/FND_ASSURANCE_AGENT_SLICES.md"}'
  fi
}

if [ "$JSON_MODE" = true ]; then
  emit_json
  exit 0
fi

echo "FND assurance PR merge hints (read-only)"
echo "========================================"
echo "Playbook: docs/assurance/FND_ASSURANCE_AGENT_SLICES.md § Assurance PR merge playbook"
echo ""

if command -v gh >/dev/null 2>&1; then
  echo "Open assurance batch PRs (newest first):"
  gh pr list --state open --json number,title,headRefName,baseRefName \
    --jq '.[] | select(.headRefName | test("^cursor/fnd-assurance-batch[0-9]+-2916$")) | "#\(.number) \(.headRefName) → \(.baseRefName) — \(.title)"' \
    || true
  echo ""
else
  echo "(gh not available — list PRs manually; use --json for machine-readable empty set)"
  echo ""
fi

echo "Suggested order when GitHub stack merge fails:"
echo "  1. clear_stack on top child PR (if stacked)"
echo "  2. squash-merge bottom PR to master"
echo "  3. git merge origin/master on remaining branches (no force-push)"
echo "  4. close superseded parallel PRs once trunk contains the same pins"
echo "  5. refresh docs/assurance/CRITICAL_QUEUE_NEXT_SLICES.md Current head"
echo "  6. after merge: re-run this script; close listed PR numbers superseded by trunk"