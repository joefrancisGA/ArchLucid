#!/usr/bin/env bash
# Fast subset of run_optional_agent_slices.sh for PR smoke (no Api HTTP integration).
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
cd "$ROOT"

export PATH="${HOME}/.dotnet:${HOME}/.local/bin:${PATH}"

echo "== FND-109 materiality (Python + dotnet) =="
python3 scripts/tests/test_evaluate_materiality_assessment.py
python3 scripts/tests/test_correction_chain_oracle.py
python3 scripts/tests/test_fnd109_111_materiality_notice_joint.py
dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj -c Release --no-restore \
  --filter 'FullyQualifiedName~HistoricalCorrectionMaterialityAssessmentOracleHarnessTests|FullyQualifiedName~HistoricalCorrectionChainOracleHarnessTests|FullyQualifiedName~Fnd118ScopedAbsenceOracleHarnessTests'

echo "== FND-111 notice preview (Python) =="
python3 scripts/tests/test_evaluate_correction_notice_adjudication.py

echo "== FND-116 / assurance doc guards =="
python3 scripts/tests/test_print_fnd116_harness_evidence.py
python3 scripts/tests/test_fnd116_sql_pairing_doc.py
python3 scripts/tests/test_fnd116_conflict_gate_cases_smoke.py

echo "Optional agent slices PR smoke finished."