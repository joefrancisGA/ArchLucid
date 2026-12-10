# FND-158 through FND-161 engineering closeout — adaptive investigation slice

**Status:** Engineering **closed** for the bounded slices below (2026-12-09). FND-162 offline assurance, full product receipt producers, and hosted worker orchestration remain separate.

## Shipped surfaces

| FND | Deliverable |
| --- | --- |
| **158** | `EvidenceAcquisitionInvestigationScheduler` — value-per-cost heuristic scheduling (unknown costs fall back to marginal value), budget filtering, replan after completed probes; `EvidenceAcquisitionReviewWorkBridge` into review admission units. |
| **159** | Existing `ReviewWorkBudget`, `ReviewWorkAdmission`, and `ReviewBoundedWorkTests` (critical floor, settle/release, concurrency); public `InvestigationResourceBudget` contract; bridge from FND-157 candidates. `fnd162-budget-reservation` assurance + `compare_review_work_to_oracle.py` (source-linked replay). Per-id closeout: [FND159_ENGINEERING_CLOSEOUT.md](FND159_ENGINEERING_CLOSEOUT.md). |
<<<<<<< HEAD
| **160** | `ExposureSeverityHonesty` contract and `ExposureSeverityHonestyProjector` — verified vs plausible severity, budget/search limits, escalation flag without presenting inconclusive critical work as confirmed. |
| **161** | `AnalyticalRunAdequacy` contract and `AnalyticalRunAdequacyMapper` from `ReviewWorkReceipt` — exact/approximate mode, stopping outcome, no definitive conclusion unless exact completed verified run. Per-id doc: [FND-161 engineering closeout](FND161_ENGINEERING_CLOSEOUT.md). |
=======
| **160** | `ExposureSeverityHonesty` contract and `ExposureSeverityHonestyProjector` — verified vs plausible severity, budget/search limits, escalation flag without presenting inconclusive critical work as confirmed ([per-id closeout](FND160_ENGINEERING_CLOSEOUT.md)). |
| **161** | `AnalyticalRunAdequacy` contract and `AnalyticalRunAdequacyMapper` from `ReviewWorkReceipt` — exact/approximate mode, stopping outcome, no definitive conclusion unless exact completed verified run. |
>>>>>>> origin/master

Planner tweak: `ReviewEvidenceWorkPlanner.Rank` prefers `Required` reads before relevance sorting.

## Verification

```bash
export PATH="$HOME/.dotnet:$PATH"
dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj -c Release \
  --filter 'FullyQualifiedName~EvidenceAcquisitionInvestigationSchedulerTests|FullyQualifiedName~ExposureSeverityHonestyProjectorTests|FullyQualifiedName~EvidenceAcquisitionReviewWorkBridgeTests|FullyQualifiedName~ReviewBoundedWorkTests|FullyQualifiedName~AnalyticalRunAdequacyMapperTests'
dotnet run -c Release --project scripts/assurance/fnd162-budget-reservation/BudgetReservationAssurance.csproj
python3 -m unittest discover -s scripts/ci/tests -p test_evaluate_adaptive_investigation.py -v
python3 -m unittest discover -s scripts/tests -p test_fnd158_161_adaptive_closeout_smoke.py -v
```

Optional source-oracle comparison (needs Release build of assurance project):

```bash
dotnet build scripts/assurance/fnd162-budget-reservation/BudgetReservationAssurance.csproj -c Release
python3 scripts/assurance/compare_review_work_to_oracle.py \
  --command "dotnet run -c Release --no-build --project scripts/assurance/fnd162-budget-reservation/BudgetReservationAssurance.csproj -- replay"
```

## Out of scope (unchanged long-form intent)

- Hosted multi-resource worker orchestration beyond API/tick review admission (FND-162 C# product receipts closed separately; see [FND-162 engineering closeout](FND162_ENGINEERING_CLOSEOUT.md) and [assurance doc](FND162_ADAPTIVE_INVESTIGATION.md))
- Token/compute dimensions beyond API calls and worker milliseconds in production hosts
- UI/API surfacing of `ExposureSeverityHonesty` on all finding/export paths
- FND-158–161 full job orchestration across Azure ingestion pipelines