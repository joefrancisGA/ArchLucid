#!/usr/bin/env bash
# Re-trigger private-beta JwtBearer smoke via full CI workflow_dispatch on trunk.
set -euo pipefail

REPO_ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
cd "$REPO_ROOT"

REF="${1:-master}"

if ! command -v gh >/dev/null 2>&1; then
  echo "retrigger_private_beta_access_on_push: gh CLI is required" >&2
  exit 1
fi

echo "Dispatching CI (ui-e2e-live-beta-access runs on workflow_dispatch) on ref ${REF}..."
gh workflow run ci.yml --ref "$REF"

echo "Queued. Inspect with: gh run list --workflow ci.yml --branch ${REF} --limit 3"