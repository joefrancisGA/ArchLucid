# FND-158 engineering closeout — investigation scheduler

**Status:** Engineering **closed** for the delivered slice (2026-12-10). Documents and verifies value-per-cost scheduling already on `master`; no hosted multi-resource orchestration. Group context: [FND-158 through FND-161 engineering closeout](FND158_FND161_ENGINEERING_CLOSEOUT.md).

## Shipped

| Area | Deliverable |
| --- | --- |
| **Scheduler core** | `EvidenceAcquisitionInvestigationScheduler` in `ArchLucid.Application` — orders FND-157 `EvidenceAcquisitionInvestigationCandidate` probes for a scope within a remaining `InvestigationResourceBudget`. |
| **Value-per-cost heuristic** | `ValuePerCostHeuristic` divides FND-157 marginal-value tier/score by a synthetic cost (API calls, worker ms, token/compute units when present). High tiers use tier-weighted numerators so critical work is not drowned by cheap optional reads. When `CostEstimateUnavailable` is true or synthetic cost is non-positive, ordering falls back to marginal-value tier/score only (no invented utilities). |
| **Budget filtering** | `FitsBudget` drops candidates whose bounded Azure API-call and worker-millisecond estimates exceed `remainingBudget`; unknown-cost candidates remain eligible (admission still requires bounded costs via the review bridge). |
| **Scope and completion eligibility** | `PlanExecutionOrder` delegates scope/time/completed-probe filtering to `EvidenceAcquisitionCandidatePlanner.SelectForScope` before ranking. |
| **Replan after probes** | `ReplanAfterCompletedProbe` removes the finished probe and retires redundant optional reads that share the same evidence question and hypothesis when the assigned question was resolved; `MandatoryCriticalInvestigation` reads for the same question are preserved (mirrors review planner semantics). |
| **Review admission bridge** | `EvidenceAcquisitionReviewWorkBridge` maps scheduled candidates → `ReviewEvidenceRead` (required flag, question, bounded `ReviewWorkUnits`) and budgets ↔ `InvestigationResourceBudget` for FND-159 admission. Product wiring (FND-162) runs scheduler output through this bridge before `ReviewWorkAdmission`. |
| **Related planner tweak** | `ReviewEvidenceWorkPlanner.Rank` orders `Required` reads before decision-relevance sorting (group closeout note; owned by FND-159 admission closeout). |

## Verification (FND-158 scoped)

```bash
export PATH="$HOME/.dotnet:$PATH"
dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj -c Release \
  --filter 'FullyQualifiedName~EvidenceAcquisitionInvestigationScheduler'
```

### Test classes exercised

| Test | Focus |
| --- | --- |
| `EvidenceAcquisitionInvestigationSchedulerTests.PlanExecutionOrder_prefers_higher_value_per_cost_when_estimates_exist` | Cheap high-value candidate runs before expensive low-value when both fit budget. |
| `EvidenceAcquisitionInvestigationSchedulerTests.PlanExecutionOrder_excludes_candidates_that_exceed_remaining_budget` | Budget filtering removes probes that `CanAfford` rejects. |
| `EvidenceAcquisitionInvestigationSchedulerTests.ReplanAfterCompletedProbe_drops_redundant_question_but_keeps_mandatory_reads` | Successful probe with resolved question retires duplicate optional questions; mandatory critical investigation remains. |

Optional extended assurance (group closeout / FND-162; not required for this per-id doc):

```bash
dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj -c Release \
  --filter 'FullyQualifiedName~EvidenceAcquisitionReviewWorkBridgeTests'
python3 -m unittest discover -s scripts/tests -p test_fnd158_161_adaptive_closeout_smoke.py -v
```

## Out of scope (unchanged long-form intent)

- Hosted multi-resource worker orchestration beyond API/tick review admission (see FND-159 and [FND162 adaptive investigation](FND162_ADAPTIVE_INVESTIGATION.md)).
- Azure ingestion pipeline job orchestration across tenants.
- Token/compute dimensions in production hosts beyond estimates used in the heuristic denominator.
- FND-160 exposure honesty, FND-161 analytical adequacy (separate per-id / group closeouts).