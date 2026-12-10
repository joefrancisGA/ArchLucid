# FND-159 engineering closeout — review work budget admission

**Status:** Engineering **closed** for the delivered slice (2026-12-10). Documents and verifies budget admission already on `master`; no new hosted worker orchestration. Group context: [FND-158 through FND-161 engineering closeout](FND158_FND161_ENGINEERING_CLOSEOUT.md).

## Shipped

| Area | Deliverable |
| --- | --- |
| **Public budget contract** | `InvestigationResourceBudget` in `ArchLucid.Contracts` — separate, non-interchangeable Azure API-call and worker-millisecond ceilings (`CanAfford`, `Minus`). |
| **Review admission core** | `ReviewWorkBudget` (critical floor, reserve/settle, pinned critical-plan completion) and `ReviewWorkAdmission` (revision-checked store writes; no worker/Azure work before a committed hold). |
| **FND-157 bridge** | `EvidenceAcquisitionReviewWorkBridge` maps `EvidenceAcquisitionInvestigationCandidate` → `ReviewEvidenceRead` and `ReviewWorkUnits` ↔ `InvestigationResourceBudget` for FND-158 scheduling. |
| **Planner integration** | `ReviewEvidenceWorkPlanner` ranks required reads before relevance; admission owns capacity through settle/release (covered by `ReviewBoundedWorkTests`). |
| **Offline assurance** | `scripts/assurance/fnd162-budget-reservation/` — `ReviewWorkReplay`, `BudgetReservationAssurance` entrypoint, and `AdaptiveInvestigationReceiptRunner` (FND-162 product receipts; reuses this admission path). |
| **Source-linked oracle** | `scripts/assurance/compare_review_work_to_oracle.py` replays C# admission against pinned investigation worlds; CI lane `.github/workflows/fnd158-161-adaptive-investigation.yml`. |

## Verification (FND-159 scoped)

```bash
export PATH="$HOME/.dotnet:$PATH"
dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj -c Release \
  --filter 'FullyQualifiedName~ReviewBoundedWork|FullyQualifiedName~EvidenceAcquisitionReviewWorkBridge'
```

### Test classes exercised

| Test | Focus |
| --- | --- |
| `ReviewBoundedWorkTests` | Critical floor cannot be consumed by routine work; settle releases only unspent capacity; admission concurrency and cancellation; critical-plan floor release after verified completion; oracle-aligned protected-capacity world; planner ranking and required-read preservation; receipt finality gates. |
| `EvidenceAcquisitionReviewWorkBridgeTests` | Candidate cost and mandatory-critical flag preserved in `ReviewEvidenceRead`. |

Optional extended assurance (group closeout / FND-162; not required for this per-id doc):

```bash
dotnet run -c Release --project scripts/assurance/fnd162-budget-reservation/BudgetReservationAssurance.csproj
dotnet build scripts/assurance/fnd162-budget-reservation/BudgetReservationAssurance.csproj -c Release
python3 scripts/assurance/compare_review_work_to_oracle.py \
  --command "dotnet run -c Release --no-build --project scripts/assurance/fnd162-budget-reservation/BudgetReservationAssurance.csproj -- replay"
```

## Out of scope (unchanged long-form intent)

- Hosted multi-resource worker orchestration beyond API/tick review admission units in production hosts.
- Token/compute dimensions beyond API calls and worker milliseconds.
- FND-158 scheduler behavior, FND-160 exposure honesty, FND-161 adequacy mapping (separate per-id / group closeouts).
- FND-162 product receipt pinning and `evaluate_adaptive_investigation.py` compare (see [FND162 adaptive investigation](FND162_ADAPTIVE_INVESTIGATION.md)).