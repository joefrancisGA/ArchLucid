#!/usr/bin/env bash
# Optional no-SQL agent assurance slices (Cloud Agent / pre-push). Not release-smoke Gate 1.
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
cd "$ROOT"

export PATH="${HOME}/.dotnet:${HOME}/.local/bin:${PATH}"

log_section() {
  local title="$1"
  if [ -n "${GITHUB_STEP_SUMMARY:-}" ]; then
    printf '\n**%s UTC** — %s\n' "$(date -u +%H:%M:%S)" "${title}" >>"$GITHUB_STEP_SUMMARY"
  fi
  echo "== ${title} =="
}

if [ -n "${GITHUB_STEP_SUMMARY:-}" ]; then
  echo "## Optional agent slices (leg timestamps)" >>"$GITHUB_STEP_SUMMARY"
fi

log_section "FND-086 incremental equivalence (docs + pinned shadow cases)"
python3 scripts/tests/test_fnd086_assurance_doc_smoke.py
python3 scripts/tests/test_fnd086_gops18_pilot_evidence_template.py
python3 scripts/tests/test_fnd086_control_change_shadow_smoke.py
python3 scripts/tests/test_fnd086_gops18_template_shadow_sha_parity.py
python3 scripts/assurance/verify_incremental_equivalence.py \
  --case scripts/assurance/regression-evidence/fnd086-new-path.json \
  --case-sha256 ef0bdc7ff764bb849d56deb140811adfafe1e189aca5ec5a6740ec12b1a11843
python3 scripts/assurance/verify_incremental_equivalence.py \
  --case scripts/assurance/regression-evidence/fnd086-control-change-recompute.json \
  --case-sha256 7c81dcaea7d0a95055f16c83c9386e165fdfe25738cd96c963c316cbdfbe1134

log_section "FND-116 conflict gate oracle"
dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj -c Release --no-restore \
  --filter 'FullyQualifiedName~Fnd116CrossProductConflictGateHarnessTests|FullyQualifiedName~Fnd116MountedExportConflictGateTests|FullyQualifiedName~Fnd116CommitConflictGateTests'

log_section "FND-111 notice preview (C# + Python)"
dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj -c Release --no-restore \
  --filter 'FullyQualifiedName~HistoricalCorrectionNoticePreview'
python3 scripts/tests/test_evaluate_correction_notice_adjudication.py
python3 scripts/tests/test_notice_preview_parity.py
python3 scripts/tests/test_notice_preview_distinct_parity.py
python3 scripts/tests/test_fnd110_supersession_proof_template.py

log_section "FND-110 supersession pin (in-memory HTTP)"
dotnet test ArchLucid.Api.Tests/ArchLucid.Api.Tests.csproj -c Release --no-restore \
  --filter 'FullyQualifiedName~Fnd110AssessmentCorrectionPinHttpIntegrationTests'

log_section "FND-122 rollback honesty (Python + dotnet)"
python3 scripts/tests/test_fnd122_rollback_honesty_smoke.py
dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj -c Release --no-restore \
  --filter 'FullyQualifiedName~Fnd122RollbackReadinessOracleHarnessTests|FullyQualifiedName~OperationalPlanTimingRollbackHonestyFixtureTests'
dotnet test ArchLucid.Api.Tests/ArchLucid.Api.Tests.csproj -c Release --no-restore \
  --filter 'FullyQualifiedName~SignedRemediationTimingAdvisoryReaderTests'

log_section "FND-118 scoped-absence offline harness"
dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj -c Release --no-restore \
  --filter 'FullyQualifiedName~Fnd118ScopedAbsenceOracleHarnessTests'

log_section "FND-119 / FND-120 / FND-121 offline oracles"
python3 scripts/tests/test_fnd119_continuity_oracle_smoke.py
python3 scripts/tests/test_fnd119_continuity_preview_oracle_smoke.py
python3 scripts/tests/test_fnd120_policy_oracle_smoke.py
python3 scripts/tests/test_fnd121_uncertainty_oracle_smoke.py
dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj -c Release --no-restore \
  --filter 'FullyQualifiedName~Fnd119ContinuityOracleHarnessTests|FullyQualifiedName~Fnd120PolicyOracleHarnessTests|FullyQualifiedName~Fnd121UncertaintyOracleHarnessTests'

log_section "FND-109 materiality assessment oracle"
python3 scripts/tests/test_evaluate_materiality_assessment.py
dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj -c Release --no-restore \
  --filter 'FullyQualifiedName~HistoricalCorrectionMaterialityAssessmentOracleHarnessTests|FullyQualifiedName~HistoricalCorrectionChainOracleHarnessTests|FullyQualifiedName~HistoricalCorrectionNoticePreviewDistinctParityHarnessTests'

log_section "Assurance helper smoke (Python)"
python3 scripts/tests/test_print_fnd116_harness_evidence.py
python3 scripts/tests/test_correction_chain_oracle.py
python3 scripts/tests/test_fnd109_111_materiality_notice_joint.py
python3 scripts/tests/test_fnd116_conflict_gate_cases_smoke.py
python3 scripts/tests/test_fnd116_sql_pairing_doc.py
python3 scripts/tests/test_fnd116_disposable_sql_pairing_meta_smoke.py
python3 scripts/tests/test_fnd118_scoped_absence_oracle.py

python3 scripts/tests/test_assurance_batch_lane_index_ratchet.py
python3 scripts/tests/test_fnd118_119_120_oracle_schema_joint_guard.py
python3 scripts/tests/test_fnd122_offline_discovery_meta_smoke.py
python3 scripts/tests/test_fnd122_operational_plan_workflow_paths_ratchet.py
python3 scripts/tests/test_optional_agent_slices_pr_smoke_parity.py
python3 scripts/tests/test_fnd_assurance_merge_hints.py
python3 scripts/tests/test_fnd122_oracle_schema_joint_guard.py
python3 scripts/tests/test_fnd110_live_catalog_workflow_smoke.py
python3 scripts/tests/test_fnd115_playwright_matrix_catalog_ratchet.py
python3 scripts/tests/test_focused_api_sql_cases_count_ratchet.py
python3 scripts/tests/test_fnd122_offline_assurance_workflow_paths_ratchet.py
python3 scripts/tests/test_fnd115_list_tags_ratchet.py
python3 scripts/tests/test_optional_pr_smoke_paths_ratchet.py

log_section "FND-167 test discovery reconciliation"
python3 scripts/ci/reconcile_test_scope.py verify-inventories
python3 -m unittest scripts.ci.tests.test_test_runner_reconciliation -v
python3 scripts/tests/test_fnd167_engineering_closeout_smoke.py

echo "Optional agent slices finished (FND assurance agent batches 10–32 legs: FND-086 shadow/doc, materiality/chain/notice preview, FND-116 gate + SQL twin, FND-110 HTTP pin, FND-118–122 offline harnesses + Python smoke, joint FND-109/111)."
echo "Index: docs/assurance/FND_ASSURANCE_AGENT_SLICES.md · CRITICAL_QUEUE_NEXT_SLICES.md · RELEASE_SMOKE.md."