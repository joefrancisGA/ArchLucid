# FND assurance — agent-owned slices (index)

Read-only index for engineering agents and Cloud Agent pre-push checks. Not a merge authorization or production enablement plan.

## Agent batch lanes (10–32 summary)

| Batch | Branch prefix | Primary themes |
| --- | --- | --- |
| **10** | `cursor/fnd-assurance-batch10-2916` | Materiality Python, chain oracle, optional PR smoke, FND-115 deep link, FND-110 activity export, FND-116 SQL guard |
| **11** | `cursor/fnd-assurance-batch11-2916` | Chain Python leg, FND-118 PR smoke, sealed-manifest E2E, manifest wire, impacts shell |
| **12** | `cursor/fnd-assurance-batch12-2916` | Narrow FND-110 Api smoke, hub/drift snapshot pins, governance export coherence |
| **13** | `cursor/fnd-assurance-batch13-2916` | PreviewDistinct Python parity, chain inconclusive/unresolved, tab coherence helper |
| **14** | `cursor/fnd-assurance-batch14-2916` | Diagrams/attack-path pins, notice preview script split, create-home `graphSnapshotId` |
| **15** | `cursor/fnd-assurance-batch15-2916` | RecordedRequired chain row, joint notice cases, engineering shell href pins, FND-110 Playwright matrix |
| **16** | `cursor/fnd-assurance-batch16-2916` | Drift shell href vitest, chain VerifiedNoChange + RecordedRequired, FND-116 schema guard, sealed list E2E hardening |
| **17** | `cursor/fnd-assurance-batch17-2916` | Hub/drift/create-home Playwright href pins, chain unverified no-change, notice adjudication row, FND-110 list-detail matrix |
| **18** | `cursor/fnd-assurance-batch18-2916` | Diagrams href pin, dedicated create-home run id, distinct/chain oracle rows, hub coverage pin, sealed list export |
| **19** | `cursor/fnd-assurance-batch19-2916` | Diagram-reconcile href pin, create-home route helper, hub hook vitest, sealed list `data-testid` |
| **20** | `cursor/fnd-assurance-batch20-2916` | Deep-link popup snapshotId, mock `runId` option, distinct unverified guard, diagrams snapshot pin |
| **21** | `cursor/fnd-assurance-batch21-2916` | Diagrams coverage pin, impacts shell positive E2E, contradiction-review CI, materiality/joint oracles, deliverables export |
| **22** | `cursor/fnd-assurance-batch22-2916` | Oracle schema guards, linked-run coverage, Path inspect href pins, Overview correction strip E2E |
| **23** | `cursor/fnd-assurance-batch23-2916` | (parallel) Joint/chain/materiality pins, FND-118 Python, remediation-factory — merge with 24 or land via #10057 |
| **24** | `cursor/fnd-assurance-batch24-2916` | FND-119–122 optional/PR smoke wiring, remediation-factory + governance download mocks, oracle expansions |
| **25** | `cursor/fnd-assurance-batch25-2916` | Preview oracle smoke, schema guards, batch-23 pin catch-up, FND-119/120 PR dotnet, queue refresh |
| **26** | `cursor/fnd-assurance-batch26-2916` | FND-086 G-OPS-18 template + doc smoke, pinned shadow leg, FND-116 pairing clarity |
| **27** | `cursor/fnd-assurance-batch27-2916` | Control-change shadow, commit conflict gate dotnet, index ratchet, FND-121 PR smoke |
| **28** | `cursor/fnd-assurance-batch28-2916` | FND-086 dual shadow runner, FND-116 SQL adjunct pairing, merge playbook, FND-122 ops discoverability |
| **29** | `cursor/fnd-assurance-batch29-2916` | G-OPS-18 owner checklist, FND-116 commit-output SQL twin, 118–120 schema joint guard, merge hints script, PR timing notes |
| **30** | `cursor/fnd-assurance-batch30-2916` | 118–121 schema helper, FND-116 SQL meta-smoke, diagrams catalog, FND-110 live catalog workflow, runner UTC stamps |
| **31** | `cursor/fnd-assurance-batch31-2916` | FND-122 schema paths, FND-115 matrix ratchet, focused SQL floor, merge hints JSON, PR smoke timestamps |
| **32** | `cursor/fnd-assurance-batch32-2916` | FND-122 workflow paths, FND-115 --list-tags, PR smoke path ratchet, merge-hints workflow, agent pre-push index |

Authoritative per-slice tables: [CRITICAL_QUEUE_NEXT_SLICES.md](CRITICAL_QUEUE_NEXT_SLICES.md).

### Optional runner timing (informational)

| Script | Typical ubuntu-latest wall-clock | Notes |
| --- | --- | --- |
| `run_optional_agent_slices_pr_smoke.sh` | ~12–18 min | PR path-filter job; no FND-086 shadow legs |
| `run_optional_agent_slices.sh` | ~25–45 min | Includes two pinned FND-086 `verify_incremental_equivalence` shadows |

Exceeding these budgets usually indicates restore contention or shadow SHA drift — not an automatic failure.

### Assurance PR merge playbook (2026-12-07)

1. Prefer **one PR → `master`** when GitHub stacked merges block the CLI (`gh pr merge` returns async-stack error).
2. **Unstack** children with GitHub stack UI or `update_pr` `clear_stack: true` on the top PR (dissolves the whole stack).
3. Merge **bottom** open PRs to `master` first; if the child base branch was deleted, **`git merge origin/master`** on the child branch (no force-push — branch rules may forbid it) then merge or open a replacement PR.
4. Close superseded parallel PRs (**#10057**, **#10066**) once trunk contains the same pins.
5. After trunk moves, refresh **Current head** + batch lane table in [CRITICAL_QUEUE_NEXT_SLICES.md](CRITICAL_QUEUE_NEXT_SLICES.md).
6. Run `bash scripts/assurance/print_fnd_assurance_merge_hints.sh` (or `--json`) to list open `cursor/fnd-assurance-batch*-2916` PRs before merging; close superseded PRs after trunk moves.

### Assurance PR stack (legacy hint)

When stacks work, merge or rebase **bottom-up** (`cursor/fnd-assurance-batch{N}-2916`). Verify each PR **base** matches the parent's head before merge.

## Agent pre-push (engineering)

| When | Command / workflow |
| --- | --- |
| Fast PR gate (path-filtered) | `bash scripts/ci/run_optional_agent_slices_pr_smoke.sh` → `pr-optional-agent-slices-smoke.yml` |
| Full offline harness (no disposable SQL in PR smoke) | `bash scripts/ci/run_optional_agent_slices.sh` |
| FND-116 disposable SQL | `pr-focused-api-sql.yml` (staging agents / CI only) |
| FND-115 mock Playwright matrix | `pr-fnd115-architecture-hub-contradiction.yml` · tags via `run_fnd115_workbench_contradiction_e2e.sh --list-tags` |
| Operator command catalog | Actions → **FND assurance manual slice catalog** |
| Open batch PR inventory | `bash scripts/assurance/print_fnd_assurance_merge_hints.sh` or Actions → **FND assurance merge hints** |

### PR smoke leg order (`run_optional_agent_slices_pr_smoke.sh`)

1. FND-109 materiality (Python + scoped dotnet)  
2. FND-111 notice preview (Python)  
3. FND-116 / assurance doc guards (Python smokes incl. FND-118–122 JSON guards)  
4. FND-086 pilot doc + template smoke  
5. FND-116 `Fnd116CommitConflictGateTests` (Application.Tests)  
6. FND-119 / FND-120 / FND-121 offline harness (scoped dotnet)  
7. FND-110 narrow Api HTTP wire contract test  

UTC leg timestamps append to `GITHUB_STEP_SUMMARY` when present (`log_section`).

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
# | @fnd115-engineering-case-deep-link | @fnd115-engineering-impacts-shell | @fnd115-architecture-create-home
# | @fnd115-contradiction-review
```

## JSON oracles

| ID | File | C# harness | Python mirror |
| --- | --- | --- | --- |
| **FND-116** | `tests/assurance/fnd116/conflict-gate-cases.json` | `Fnd116CrossProductConflictGateHarnessTests` | — |
| **FND-111 Preview** | `tests/assurance/fnd111/notice-preview-parity-cases.json` | `HistoricalCorrectionNoticePreviewParityHarnessTests` | `scripts/tests/test_notice_preview_parity.py` |
| **FND-111 PreviewDistinct** | `tests/assurance/fnd111/notice-preview-distinct-parity-cases.json` | `HistoricalCorrectionNoticePreviewDistinctParityHarnessTests` | `scripts/tests/test_notice_preview_distinct_parity.py` |
| **FND-193 (FND-187)** | `tests/assurance/fnd193/ai-agent-exposure-regression-cases.json` | `AiAgentExposureFnd193RegressionGateTests` | `scripts/tests/test_fnd193_ai_agent_exposure_oracle.py` |
| **FND-118** | `tests/assurance/fnd118/scoped-absence-oracle-cases.json` | `Fnd118ScopedAbsenceOracleHarnessTests` | `scripts/tests/test_fnd118_scoped_absence_oracle.py` |
| **FND-119 continuity** | `tests/assurance/fnd119/continuity-oracle-cases.json` | `Fnd119ContinuityOracleHarnessTests` | `scripts/tests/test_fnd119_continuity_oracle_smoke.py` |
| **FND-119 continuity preview** | `tests/assurance/fnd119/continuity-preview-oracle-cases.json` | `Fnd119ContinuityOracleHarnessTests` (preview fact) | `scripts/tests/test_fnd119_continuity_preview_oracle_smoke.py` |
| **FND-120 policy** | `tests/assurance/fnd120/policy-evaluator-oracle-cases.json` | `Fnd120PolicyOracleHarnessTests` | `scripts/tests/test_fnd120_policy_oracle_smoke.py` |
| **FND-121 uncertainty** | `tests/assurance/fnd121/uncertainty-oracle-cases.json` | `Fnd121UncertaintyOracleHarnessTests` | `scripts/tests/test_fnd121_uncertainty_oracle_smoke.py` |
| **FND-109 campaign assess** | `tests/assurance/fnd109/materiality-assessment-oracle-cases.json` | `HistoricalCorrectionMaterialityAssessmentOracleHarnessTests` | `scripts/tests/test_evaluate_materiality_assessment.py` |
| **FND-109/110/111 chain** | `tests/assurance/fnd109_110_111/correction-chain-oracle-cases.json` | `HistoricalCorrectionChainOracleHarnessTests` | `scripts/tests/test_correction_chain_oracle.py` |
| **FND-109/111 joint** | `tests/assurance/fnd109_111/joint-materiality-notice-mini.json` | — | `scripts/tests/test_fnd109_111_materiality_notice_joint.py` |
| **FND-116 cases smoke** | `tests/assurance/fnd116/conflict-gate-cases.json` | `Fnd116CrossProductConflictGateHarnessTests` | `scripts/tests/test_fnd116_conflict_gate_cases_smoke.py` |
| **FND-122 rollback** | `tests/assurance/fnd122/rollback-readiness-*.json` | `Fnd122RollbackReadinessOracleHarnessTests`, `OperationalPlanTimingRollbackHonestyFixtureTests` | `scripts/tests/test_fnd122_rollback_honesty_smoke.py` |

## Ops / evidence helpers

| Script | Purpose |
| --- | --- |
| `scripts/assurance/print_fnd116_harness_evidence.py` | Copy-paste FND-116 case list for pilot / RC notes |
| `scripts/assurance/print_fnd086_gops18_pilot_evidence_template.py` | G-OPS-18 / FND-086 pilot evidence block (no credentials) |
| `scripts/tests/test_fnd086_assurance_doc_smoke.py` | FND-086 doc ↔ fixtures ↔ FND-116 pilot oracle ids |
| `scripts/assurance/print_fnd110_live_supersession_proof_template.py` | Disposable SQL + curl placeholders (FND-110) |
| `scripts/assurance/print_fnd_assurance_merge_hints.sh` | Open assurance batch PR list + merge order reminder |

`pr-focused-api-sql.yml` appends FND-116 harness summary to the GitHub job summary when FND-116 SQL slices run.

## CI workflows (PR)

| Workflow | Scope |
| --- | --- |
| `pr-optional-agent-slices-smoke.yml` | Fast `run_optional_agent_slices_pr_smoke.sh` (Python oracles + scoped dotnet + narrow FND-110 Api test) |
| `pr-fnd115-architecture-hub-contradiction.yml` | FND-115 workbench contradiction mocks (hub, diagrams, drift, diagram-reconcile) |
| `fnd193-ai-agent-exposure-assurance.yml` | FND-187 / FND-193 pinned AI agent exposure regression gate |
| `fnd118-offline-assurance.yml` | FND-118 scoped-absence + DNS HTTP synthetic |
| `fnd119-offline-assurance.yml` | FND-119 continuity + preview oracle + signed continuity source tests |
| `fnd120-offline-assurance.yml` | FND-120 policy evaluator oracle |
| `fnd121-offline-assurance.yml` | FND-121 uncertainty oracle + Python smoke |
| `fnd122-offline-assurance.yml` | FND-122 rollback honesty oracle + mounted timing advisory HTTP |
| `pr-operational-plan-review.yml` | FND-122 preflight + signed operational plan approval + disposable SQL |
| `pr-fnd110-supersession-proof-template.yml` | FND-110 ops curl template smoke |
| `fnd110-live-supersession-catalog.yml` | workflow_dispatch command catalog (no SQL) |
| `fnd-assurance-merge-hints.yml` | workflow_dispatch merge playbook + open PR list (`--json`) |
| `pr-focused-api-sql.yml` | Disposable SQL including FND-116 storage conflict pairing; job summary cites commit-gate dotnet filter |
| `pr-operational-plan-review.yml` | FND-122 signed operational plan approval + disposable SQL |
| `fnd122-offline-assurance.yml` | FND-122 rollback honesty + mounted timing advisory |

## Manual catalog (workflow_dispatch)

GitHub **Actions → FND assurance manual slice catalog** (`.github/workflows/fnd-assurance-manual-slice-catalog.yml`) prints commands per slice without running full release-smoke.

## Release-smoke pointer

See `docs/library/RELEASE_SMOKE.md` § Linux / Cloud Agent for Gate 1 vs optional agent slices.

## Owner-only (not agent batches)

Live collection (**FND-118**), **G-OPS-18** pilot rehearsal, **G-OPS-21** retention (**FND-108**), customer notice delivery (**FND-111 4c**).