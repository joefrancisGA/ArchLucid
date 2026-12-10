#!/usr/bin/env bash
# Merge origin/master into each open PR head branch to clear trunk-guard / compile cascades.
# Skips forks and branches that do not merge cleanly (reports conflict list).
set -euo pipefail

REPO_ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
cd "$REPO_ROOT"

if ! command -v gh >/dev/null 2>&1; then
  echo "::error::gh CLI is required" >&2
  exit 1
fi

ORIGINAL_BRANCH="$(git branch --show-current)"
git fetch origin master

REPO_OWNER="$(gh repo view --json owner -q .owner.login)"
mapfile -t ROWS < <(gh pr list --state open --limit 200 --json number,headRefName,headRepositoryOwner --jq '.[] | "\(.number)\t\(.headRefName)\t\(.headRepositoryOwner.login)"')

UPDATED=()
CONFLICTS=()
SKIPPED=()
PUSH_FAILED=()

for row in "${ROWS[@]}"; do
  IFS=$'\t' read -r number branch owner <<< "$row"
  if [ "$owner" != "$REPO_OWNER" ]; then
    SKIPPED+=("#${number} (fork)")
    continue
  fi

  if ! git fetch origin "$branch" --quiet 2>/dev/null; then
    SKIPPED+=("#${number} (fetch failed: ${branch})")
    continue
  fi

  git checkout -B "_pr-refresh-${number}" "origin/${branch}" --quiet

  if ! git merge origin/master -m "chore(ci): merge master into ${branch} for trunk guard refresh" --no-edit; then
    git merge --abort 2>/dev/null || true
    CONFLICTS+=("#${number} ${branch}")
    continue
  fi

  if git push origin "HEAD:${branch}"; then
    UPDATED+=("#${number}")
    continue
  fi

  git fetch origin "$branch" --quiet 2>/dev/null || true
  if git merge "origin/${branch}" -m "chore(ci): reconcile remote ${branch} after master merge" --no-edit \
    && git push origin "HEAD:${branch}"; then
    UPDATED+=("#${number} (reconciled)")
    continue
  fi

  git merge --abort 2>/dev/null || true
  PUSH_FAILED+=("#${number} ${branch}")
done

git checkout "${ORIGINAL_BRANCH}" --quiet 2>/dev/null || git checkout master --quiet

echo "Updated: ${#UPDATED[@]} — ${UPDATED[*]:-none}"
echo "Conflicts: ${#CONFLICTS[@]} — ${CONFLICTS[*]:-none}"
echo "Push failed: ${#PUSH_FAILED[@]} — ${PUSH_FAILED[*]:-none}"
echo "Skipped: ${#SKIPPED[@]} — ${SKIPPED[*]:-none}"

if [ "${#CONFLICTS[@]}" -gt 0 ] || [ "${#PUSH_FAILED[@]}" -gt 0 ]; then
  exit 2
fi