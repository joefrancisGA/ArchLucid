#!/usr/bin/env bash
# Fast subset of run_optional_agent_slices.sh for PR smoke (no Api HTTP integration).
# JSON oracles exercised here: correction-chain-oracle-cases.json, notice-preview-parity-cases.json,
# notice-preview-distinct-parity-cases.json, joint-materiality-notice-mini.json (via Python mirrors).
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
  echo "## Optional agent slices PR smoke (leg timestamps)" >>"$GITHUB_STEP_SUMMARY"
fi

log_section "FND-109 materiality (Python + dotnet)"
python3 scripts/tests/test_evaluate_materiality_assessment.py
python3 scripts/tests/test_correction_chain_oracle.py
python3 scripts/tests/test_fnd109_111_materiality_notice_joint.py
python3 scripts/tests/test_notice_preview_parity.py
python3 scripts/tests/test_notice_preview_distinct_parity.py
dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj -c Release --no-restore \
  --filter 'FullyQualifiedName~HistoricalCorrectionMaterialityAssessmentOracleHarnessTests|FullyQualifiedName~HistoricalCorrectionChainOracleHarnessTests|FullyQualifiedName~HistoricalCorrectionNoticePreviewParityHarnessTests|FullyQualifiedName~HistoricalCorrectionNoticePreviewDistinctParityHarnessTests|FullyQualifiedName~Fnd118ScopedAbsenceOracleHarnessTests|FullyQualifiedName~Fnd122RollbackReadinessOracleHarnessTests'

log_section "FND-111 notice preview (Python)"
python3 scripts/tests/test_evaluate_correction_notice_adjudication.py

log_section "FND-116 / assurance doc guards"
python3 scripts/tests/test_print_fnd116_harness_evidence.py
python3 scripts/tests/test_fnd116_sql_pairing_doc.py
python3 scripts/tests/test_fnd116_conflict_gate_cases_smoke.py
python3 scripts/tests/test_fnd116_disposable_sql_pairing_meta_smoke.py
python3 scripts/tests/test_fnd118_scoped_absence_oracle.py
python3 scripts/tests/test_fnd193_ai_agent_exposure_oracle.py
python3 scripts/tests/test_fnd119_continuity_oracle_smoke.py
python3 scripts/tests/test_fnd120_policy_oracle_smoke.py
python3 scripts/tests/test_fnd121_uncertainty_oracle_smoke.py
python3 scripts/tests/test_fnd122_rollback_honesty_smoke.py
python3 scripts/tests/test_fnd122_oracle_schema_joint_guard.py
python3 scripts/tests/test_fnd119_continuity_preview_oracle_smoke.py

log_section "FND-086 pilot doc + template smoke"
python3 scripts/tests/test_fnd086_assurance_doc_smoke.py
python3 scripts/tests/test_fnd086_gops18_pilot_evidence_template.py
python3 scripts/tests/test_fnd086_control_change_shadow_smoke.py
python3 scripts/tests/test_fnd086_gops18_template_shadow_sha_parity.py
python3 scripts/tests/test_assurance_batch_lane_index_ratchet.py
python3 scripts/tests/test_fnd118_119_120_oracle_schema_joint_guard.py
python3 scripts/tests/test_fnd122_offline_discovery_meta_smoke.py
python3 scripts/tests/test_optional_agent_slices_pr_smoke_parity.py
python3 scripts/tests/test_fnd_assurance_merge_hints.py
python3 scripts/tests/test_fnd122_operational_plan_workflow_paths_ratchet.py
python3 scripts/tests/test_script_workflow_pull_request_paths_ratchet.py
python3 scripts/ci/tests/test_script_workflow_pr_paths.py
python3 scripts/tests/test_fnd110_live_catalog_workflow_smoke.py
python3 scripts/tests/test_fnd115_playwright_matrix_catalog_ratchet.py
python3 scripts/tests/test_focused_api_sql_cases_count_ratchet.py
python3 scripts/tests/test_fnd122_offline_assurance_workflow_paths_ratchet.py
python3 scripts/tests/test_fnd115_list_tags_ratchet.py
python3 scripts/tests/test_optional_pr_smoke_paths_ratchet.py
python3 scripts/tests/test_fnd187_inventory_closeout_smoke.py
python3 scripts/tests/test_fnd140_evidence_smoke.py
python3 scripts/tests/test_fnd140_workflows_registered_smoke.py
python3 scripts/tests/test_fnd140_preflight_gates_smoke.py
python3 scripts/tests/test_fnd140_closeout_doc_smoke.py
python3 scripts/tests/test_fnd191_engineering_closeout_smoke.py
python3 scripts/tests/test_fnd192_foundry_visibility_decision_smoke.py
python3 scripts/tests/test_fnd192_foundry_lab_package_analyzer.py
python3 scripts/tests/test_fnd194_inventory_guardrails_id_smoke.py
python3 scripts/tests/test_fnd194_forensic_reader_get_budget_smoke.py
python3 scripts/tests/test_fnd194_inventory_guardrails_closeout_smoke.py
python3 scripts/tests/test_fnd146_150_second_order_smoke.py

log_section "FND-194 inventory guardrails oracle (Integrations.AzureExtractor.Tests)"
dotnet test ArchLucid.Integrations.AzureExtractor.Tests/ArchLucid.Integrations.AzureExtractor.Tests.csproj -c Release --no-restore \
  --filter 'FullyQualifiedName~InventoryFloorFnd194GuardrailsOracleTests'
python3 scripts/tests/test_fnd191_inventory_collector_companion_smoke.py
python3 scripts/tests/test_fnd191_inventory_collector_companion_closeout_smoke.py
python3 scripts/tests/test_fnd185_fnd186_ai_exposure_remainder_smoke.py
python3 scripts/tests/test_fnd185_fnd186_engineering_closeout_smoke.py
python3 scripts/tests/test_fnd193_engineering_closeout_smoke.py
python3 scripts/tests/test_fnd199_engineering_closeout_smoke.py
python3 scripts/tests/test_fnd197_engineering_closeout_smoke.py
python3 -m unittest scripts.tests.test_fnd197_disposable_catalog_contract -q
python3 scripts/tests/test_fnd169_engineering_closeout_smoke.py
python3 scripts/tests/test_fnd196_engineering_closeout_smoke.py
python3 scripts/tests/test_fnd198_engineering_closeout_smoke.py
PYTHONPATH=scripts/ci python3 -m unittest scripts.ci.tests.test_stryker_scheduled_matrix -q
python3 scripts/tests/test_fnd138_139_closeout_doc_smoke.py
python3 scripts/tests/test_fnd102_closeout_smoke.py
python3 scripts/ci/check_forty_seven_quality_score_unblock.py
python3 scripts/tests/test_forty_seven_quality_score_unblock.py

log_section "FND-221–226 operator decision follow-ups"
python3 scripts/ci/check_fnd221_223_operator_decision_followups.py
python3 scripts/tests/test_fnd221_223_engineering_closeout_smoke.py
python3 scripts/ci/check_fnd224_226_decision_workflows.py
python3 scripts/tests/test_fnd224_226_engineering_closeout_smoke.py
dotnet test ArchLucid.Core.Tests/ArchLucid.Core.Tests.csproj -c Release --no-restore \
  --filter 'FullyQualifiedName~OperatorDecisionFollowUpTests'
dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj -c Release --no-restore \
  --filter 'FullyQualifiedName~SecureNowOperatorDecisionFollowUpComposerTests'
python3 scripts/tests/test_fnd208_211_engineering_closeout_smoke.py
python3 scripts/tests/test_fnd208_210_score_unblock_backlog_smoke.py
python3 scripts/tests/test_fnd185_inventory_floor_closeout_smoke.py
python3 scripts/tests/test_fnd188_inventory_auto_flatten_closeout_smoke.py
python3 scripts/tests/test_fnd189_inventory_storage_manifest_smoke.py
python3 scripts/tests/test_fnd189_inventory_manifest_closeout_smoke.py

log_section "FND-189 inventory manifest + engine read guards (Integrations.AzureExtractor.Tests)"
dotnet test ArchLucid.Integrations.AzureExtractor.Tests/ArchLucid.Integrations.AzureExtractor.Tests.csproj -c Release --no-restore \
  --filter 'FullyQualifiedName~InventoryFloorFnd189'

python3 scripts/tests/test_fnd190_inventory_data_flow_floor_smoke.py
python3 scripts/tests/test_fnd190_inventory_data_flow_closeout_smoke.py

log_section "FND-190 data-flow floor package slice (Application.Tests)"
dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj -c Release --no-restore \
  --filter 'FullyQualifiedName~InventoryFloorFnd190PackageSliceTests'

log_section "FND-116 commit conflict gate (Application.Tests)"
dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj -c Release --no-restore \
  --filter 'FullyQualifiedName~Fnd116CommitConflictGateTests'

log_section "FND-119 / FND-120 / FND-121 offline harness (scoped dotnet)"
dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj -c Release --no-restore \
  --filter 'FullyQualifiedName~Fnd119ContinuityOracleHarnessTests|FullyQualifiedName~Fnd120PolicyOracleHarnessTests|FullyQualifiedName~Fnd121UncertaintyOracleHarnessTests'

log_section "FND-110 manifest wire contract (narrow Api HTTP)"
dotnet restore ArchLucid.Api.Tests/ArchLucid.Api.Tests.csproj
dotnet test ArchLucid.Api.Tests/ArchLucid.Api.Tests.csproj -c Release --no-restore \
  --filter 'FullyQualifiedName~Fnd110AssessmentCorrectionPinHttpIntegrationTests.GetStatus_json_shape_matches_manifest_detail_consumer_contract'

echo "Optional agent slices PR smoke finished."
if [ -n "${GITHUB_STEP_SUMMARY:-}" ]; then
  {
    echo ""
    echo "### Optional slices timing (informational — not a gate)"
    echo "| Runner | Typical ubuntu-latest budget |"
    echo "| --- | --- |"
    echo "| \`run_optional_agent_slices_pr_smoke.sh\` | ~12–18 min |"
    echo "| \`run_optional_agent_slices.sh\` (full, incl. FND-086 shadows) | ~25–45 min |"
    echo "Exceeding budget suggests hung dotnet restore or shadow fixture drift — inspect job logs before retrying."
  } >>"$GITHUB_STEP_SUMMARY"
fi