#!/usr/bin/env bash
set -euo pipefail
ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
cd "$ROOT"

if [[ -z "${ARCHLUCID_SQL_TEST:-}" ]]; then
  echo "ARCHLUCID_SQL_TEST not set; skipping FND-200 pilot ingress SQL verify."
  exit 0
fi

export PATH="${HOME}/.dotnet:${PATH}"
dotnet test ArchLucid.Persistence.Tests/ArchLucid.Persistence.Tests.csproj \
  --filter 'FullyQualifiedName~SqlPilotIngressClosureVerificationJsonTests' \
  -v minimal