#!/usr/bin/env bash
# Optional no-SQL agent assurance slices (Cloud Agent / pre-push). Not release-smoke Gate 1.
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
cd "$ROOT"

export PATH="${HOME}/.dotnet:${HOME}/.local/bin:${PATH}"

echo "== FND-116 conflict gate oracle =="
dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj -c Release --no-restore \
  --filter 'FullyQualifiedName~Fnd116CrossProductConflictGateHarnessTests|FullyQualifiedName~Fnd116MountedExportConflictGateTests'

echo "== FND-111 notice preview (C# + Python) =="
dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj -c Release --no-restore \
  --filter 'FullyQualifiedName~HistoricalCorrectionNoticePreview'
python3 scripts/tests/test_evaluate_correction_notice_adjudication.py
python3 scripts/tests/test_fnd110_supersession_proof_template.py

echo "== FND-110 supersession pin (in-memory HTTP) =="
dotnet test ArchLucid.Api.Tests/ArchLucid.Api.Tests.csproj -c Release --no-restore \
  --filter 'FullyQualifiedName~Fnd110AssessmentCorrectionPinHttpIntegrationTests'

echo "== FND-118 scoped-absence offline harness =="
dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj -c Release --no-restore \
  --filter 'FullyQualifiedName~Fnd118ScopedAbsenceOracleHarnessTests'

echo "Optional agent slices finished. See docs/library/RELEASE_SMOKE.md § Linux / Cloud Agent."