# FND assurance — agent-owned slices (index)

Read-only index for engineering agents and Cloud Agent pre-push checks. Not a merge authorization or production enablement plan.

## One-shot shell runner (no SQL)

From repo root:

```bash
bash scripts/ci/run_optional_agent_slices.sh
```

Covers FND-116 conflict gate oracle, FND-111 notice preview parity, FND-110 in-memory supersession HTTP pin, FND-118 scoped-absence harness, and optional `print_fnd116` / materiality oracle smoke tests.

## FND-115 workbench contradiction (mock Playwright)

From repo root (matches `pr-fnd115-architecture-hub-contradiction.yml` tags):

```bash
bash scripts/ci/run_fnd115_workbench_contradiction_e2e.sh '@fnd115-architecture-hub'
# other tags: @fnd115-diagrams-workbench | @fnd115-drift-workbench | @fnd115-diagram-reconcile
# | @fnd115-engineering-case-deep-link | @fnd115-engineering-impacts-shell
```

## JSON oracles

| ID | File | C# harness | Python mirror |
| --- | --- | --- | --- |
| **FND-116** | `tests/assurance/fnd116/conflict-gate-cases.json` | `Fnd116CrossProductConflictGateHarnessTests` | — |
| **FND-111 Preview** | `tests/assurance/fnd111/notice-preview-parity-cases.json` | `HistoricalCorrectionNoticePreviewParityHarnessTests` | `scripts/tests/test_evaluate_correction_notice_adjudication.py` |
| **FND-111 PreviewDistinct** | `tests/assurance/fnd111/notice-preview-distinct-parity-cases.json` | `HistoricalCorrectionNoticePreviewDistinctParityHarnessTests` | `scripts/tests/test_notice_preview_distinct_parity.py` |
| **FND-118** | `tests/assurance/fnd118/scoped-absence-oracle-cases.json` | `Fnd118ScopedAbsenceOracleHarnessTests` | — |
| **FND-109 campaign assess** | `tests/assurance/fnd109/materiality-assessment-oracle-cases.json` | `HistoricalCorrectionMaterialityAssessmentOracleHarnessTests` | `scripts/tests/test_evaluate_materiality_assessment.py` |
| **FND-109/110/111 chain** | `tests/assurance/fnd109_110_111/correction-chain-oracle-cases.json` | `HistoricalCorrectionChainOracleHarnessTests` | `scripts/tests/test_correction_chain_oracle.py` |
| **FND-109/111 joint** | `tests/assurance/fnd109_111/joint-materiality-notice-mini.json` | — | `scripts/tests/test_fnd109_111_materiality_notice_joint.py` |
| **FND-116 cases smoke** | `tests/assurance/fnd116/conflict-gate-cases.json` | `Fnd116CrossProductConflictGateHarnessTests` | `scripts/tests/test_fnd116_conflict_gate_cases_smoke.py` |

## Ops / evidence helpers

| Script | Purpose |
| --- | --- |
| `scripts/assurance/print_fnd116_harness_evidence.py` | Copy-paste FND-116 case list for pilot / RC notes |
| `scripts/assurance/print_fnd110_live_supersession_proof_template.py` | Disposable SQL + curl placeholders (FND-110) |

`pr-focused-api-sql.yml` appends FND-116 harness summary to the GitHub job summary when FND-116 SQL slices run.

## CI workflows (PR)

| Workflow | Scope |
| --- | --- |
| `pr-optional-agent-slices-smoke.yml` | Fast `run_optional_agent_slices_pr_smoke.sh` (Python oracles + scoped dotnet + narrow FND-110 Api test) |
| `pr-fnd115-architecture-hub-contradiction.yml` | FND-115 workbench contradiction mocks (hub, diagrams, drift, diagram-reconcile) |
| `fnd118-offline-assurance.yml` | FND-118 scoped-absence + DNS HTTP synthetic |
| `pr-fnd110-supersession-proof-template.yml` | FND-110 ops curl template smoke |
| `pr-focused-api-sql.yml` | Disposable SQL including FND-116 storage conflict pairing |

## Manual catalog (workflow_dispatch)

GitHub **Actions → FND assurance manual slice catalog** (`.github/workflows/fnd-assurance-manual-slice-catalog.yml`) prints commands per slice without running full release-smoke.

## Release-smoke pointer

See `docs/library/RELEASE_SMOKE.md` § Linux / Cloud Agent for Gate 1 vs optional agent slices.

## Owner-only (not agent batches)

Live collection (**FND-118**), **G-OPS-18** pilot rehearsal, **G-OPS-21** retention (**FND-108**), customer notice delivery (**FND-111 4c**).