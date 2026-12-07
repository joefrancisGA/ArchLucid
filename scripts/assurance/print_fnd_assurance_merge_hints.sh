#!/usr/bin/env bash
# Read-only: print merge order hints for open cursor/fnd-assurance-batch*-2916 PRs.
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
cd "$ROOT"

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
  echo "(gh not available — list PRs manually)"
  echo ""
fi

echo "Suggested order when GitHub stack merge fails:"
echo "  1. clear_stack on top child PR (if stacked)"
echo "  2. squash-merge bottom PR to master"
echo "  3. git merge origin/master on remaining branches (no force-push)"
echo "  4. close superseded parallel PRs once trunk contains the same pins"
echo "  5. refresh docs/assurance/CRITICAL_QUEUE_NEXT_SLICES.md Current head"