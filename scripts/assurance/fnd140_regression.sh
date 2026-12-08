#!/usr/bin/env bash
# FND-140 local regression (offline receipts + harness; optional SQL when ARCHLUCID_SQL_TEST is set).
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
export PATH="${HOME}/.dotnet:${PATH:-}"

cd "$ROOT"
python3 -m unittest \
  scripts.ci.tests.test_evaluate_conditional_risk_acceptance \
  scripts.ci.tests.test_fnd140_product_receipt \
  scripts.ci.tests.test_fnd140_committed_evidence \
  scripts.ci.tests.test_fnd140_securenow_parity \
  scripts.ci.tests.test_fnd140_first_verification_slice \
  scripts.ci.tests.test_fnd140_all_worlds_checkpoints \
  scripts.ci.tests.test_fnd140_incremental_matches_full \
  scripts.ci.tests.test_fnd140_approval_digest_immutable -v
python3 -m unittest \
  scripts.tests.test_fnd140_evidence_smoke \
  scripts.tests.test_fnd140_closeout_doc_smoke \
  scripts.tests.test_fnd138_139_closeout_doc_smoke \
  scripts.tests.test_fnd140_active_backlog_smoke \
  scripts.tests.test_fnd140_regression_script_smoke \
  scripts.tests.test_fnd140_workflows_registered_smoke \
  scripts.tests.test_fnd140_preflight_gates_smoke -v
dotnet run --project scripts/assurance/fnd140-waiver-lifecycle/WaiverLifecycleAssurance.csproj -c Release >/dev/null

if [[ -n "${ARCHLUCID_SQL_TEST:-}" ]]; then
  dotnet test ArchLucid.Persistence.Tests/ArchLucid.Persistence.Tests.csproj -c Release \
    --filter 'FullyQualifiedName~SqlFnd140WriterIndexHandoffTests' --no-build 2>/dev/null \
    || dotnet test ArchLucid.Persistence.Tests/ArchLucid.Persistence.Tests.csproj -c Release \
      --filter 'FullyQualifiedName~SqlFnd140WriterIndexHandoffTests'
fi

echo "FND-140 regression: pass"