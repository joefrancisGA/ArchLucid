#!/usr/bin/env bash
# Optional FND-115 workbench contradiction mock Playwright slices (no live API).
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
UI="${ROOT}/archlucid-ui"
# Tags: @fnd115-architecture-hub | @fnd115-diagrams-workbench | @fnd115-drift-workbench
#       | @fnd115-diagram-reconcile | @fnd115-engineering-case-deep-link
#       | @fnd115-engineering-impacts-shell | @fnd115-architecture-create-home
#       | @fnd115-contradiction-review
#       | @fnd115-remediation-factory-attack-path
# Diagram-reconcile + deep-link specs pin engineering impacts href query (snapshotId / runId / findingId).
if [ "${1:-}" = "--list-tags" ]; then
  printf '%s\n' \
    '@fnd115-architecture-hub' \
    '@fnd115-diagrams-workbench' \
    '@fnd115-drift-workbench' \
    '@fnd115-diagram-reconcile' \
    '@fnd115-engineering-case-deep-link' \
    '@fnd115-engineering-impacts-shell' \
    '@fnd115-architecture-create-home' \
    '@fnd115-contradiction-review' \
    '@fnd115-remediation-factory-attack-path'
  exit 0
fi

TAG="${1:-@fnd115-architecture-hub}"

cd "$UI"

export CI=true
export NODE_OPTIONS="${NODE_OPTIONS:---max-old-space-size=6144}"
export MOCK_E2E_SECURENOW_COUPLED=1

if [[ ! -d node_modules ]]; then
  npm ci
fi

npm run build
MOCK_E2E_SKIP_NEXT_BUILD=1 npx playwright install --with-deps chromium
MOCK_E2E_SKIP_NEXT_BUILD=1 npx playwright test \
  -c playwright.mock.config.ts \
  --project=chromium \
  --grep "${TAG}"