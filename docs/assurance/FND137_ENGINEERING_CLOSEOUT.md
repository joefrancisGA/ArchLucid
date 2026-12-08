# FND-137 — engineering closeout (closed; owner staging remainder)

**Status:** Engineering scope **closed (2026-12-08, owner sign-off).** Change-driven **selection**, durable revalidation index, trusted writer handoff, FND-138/139 durable post-selection lifecycle, and FND-140 offline product receipts. Owner ops for live writer principal and staging `PublishRecordedAsync` → **G-OPS-29** / **G-ASSURANCE-46**.

## Verified engineering scope (this branch)

| Area | Evidence |
| --- | --- |
| Selector + coordinator | `ConditionalRiskAcceptanceRevalidationSelector`, `ConditionalRiskAcceptanceRevalidationCoordinator` |
| SQL index | Migration **456**, `SqlConditionalRiskAcceptanceRevalidationIndexStore` |
| Event producers | Inventory, finding, policy, run severity, audit control eval, clock checkpoint |
| FND-136 handoff | `IRiskExceptionConditionalApprovalRecordedListener`, `RiskExceptionConditionalApprovalRecordedPublisher` |
| FND-138 preview | `ConditionalRiskAcceptanceObservedEvidenceProducer`, `ConditionalRiskAcceptanceRevalidationPostSelectionEvaluator` |
| CI | `.github/workflows/fnd137-revalidation-selection.yml`, offline FND-140 harness |
| Unit tests | `FullyQualifiedName~ConditionalRiskAcceptance` (**36+** on latest slice) |

## Explicitly not closed (blocks backlog row removal)

| Item | Owner / dependency |
| --- | --- |
| Production writer principal + staging `PublishRecordedAsync` on live scopes | Owner ops (**FND-136** engineering on `master`) |
| Owner accepts FND-140 offline receipts + staging promotion plan | **FND-140** (`FND140_ENGINEERING_CLOSEOUT.md`, `FND140_STAGING_RECEIPT_CHECKLIST.md`) |
| Remove **FND-137** from `docs/ACTIVE_TECHNICAL_BACKLOG.md` | Owner sign-off |

## Recommended next engineering slices

1. **FND-136 trusted writer** — engineering on `master`; owner ops for writer principal in target envs.
2. **FND-140 offline receipts** — **shipped** (#10290, #10293, #10310); committed pins + `fnd140_regression.sh` on `master`. **Owner:** staging live receipts per `FND140_STAGING_RECEIPT_CHECKLIST.md`.
3. **Backlog closure** — after owner accepts evidence, mark this closeout **closed** and remove the FND-137 row from `ACTIVE_TECHNICAL_BACKLOG.md`.

### Slice 20
- Post-selection regression: payload `riskScore` above material threshold → FND-139 preview handoff log (`openReviews=1`).
- Active backlog row aligned with shipped engineering; `test_fnd137_active_backlog_smoke.py`.

### Slice 21
- `ConditionalRiskAcceptanceRevalidationListenerTests` — end-to-end orchestration: index sync → selection → FND-138/139 preview log for finding touch; policy-pin dedupe; clock checkpoint expiry selection.

### Slice 22
- `ConditionalRiskAcceptanceInventoryChangeAdapterTests` — failed diff incomplete-lineage widen, empty diff, material resource/surface touches.
- Listener: control touch + inventory diff-failure multi-binding selection; `test_fnd137_composition_smoke.py` for FindingsQuery DI registrations.

## FND-136 writer handoff (required before row close)

After the **trusted** elevated role persists a row to `dbo.RiskExceptionConditionalApprovals` (ArchLucidApp runtime INSERT remains denied):

1. Resolve `ProjectScopeKey` for the waiver scope.
2. Call `RiskExceptionConditionalApprovalRecordedPublisher.PublishRecordedAsync(scope, riskExceptionId, findingId)` (registers in composition; invokes `ConditionalRiskAcceptanceRevalidationApprovalRecordedListener` → index maintainer).
3. Subsequent change events continue to flow through `ConditionalRiskAcceptanceRevalidationListener` hooks already registered on inventory, findings, policy, audit eval, and clock sweep paths.

See `RiskExceptionConditionalApprovalRecordedPublisherIntegrationTests` and FND-136 backlog for durable append authority.

## Commands (local regression)

```bash
export PATH="$HOME/.dotnet:$PATH"
dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj -c Release \
  --filter 'FullyQualifiedName~ConditionalRiskAcceptance'
python3 -m unittest scripts.tests.test_fnd137_slice_smoke scripts.tests.test_fnd137_closeout_doc_smoke scripts.ci.tests.test_evaluate_conditional_risk_acceptance -v
# SQL index (disposable SQL):
# dotnet test ArchLucid.Persistence.Tests/ArchLucid.Persistence.Tests.csproj -c Release \
#   --filter 'FullyQualifiedName~SqlConditionalRiskAcceptanceRevalidationIndexTests'
```