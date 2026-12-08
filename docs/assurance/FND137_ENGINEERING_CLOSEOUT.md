# FND-137 — engineering closeout (partial — backlog row remains open)

**Status:** Engineering slice **delivered on branch** `cursor/fnd-137-revalidation-index-7751` ([PR #10217](https://github.com/joefrancisGA/ArchLucid/pull/10217)). Read-only change-driven **selection**, durable index, event producers, FND-138/139 **log-only preview**. **Not** a backlog-row closeout until FND-136 trusted publisher and FND-140 product receipts satisfy owner gates.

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
| Trusted `INSERT` into `dbo.RiskExceptionConditionalApprovals` + `PublishRecordedAsync` | **FND-136** elevated writer (ArchLucidApp INSERT denied) |
| Four ArchLucid/SecureNow full+incremental pipeline receipts | **FND-140** product evidence |
| Remove **FND-137** from `docs/ACTIVE_TECHNICAL_BACKLOG.md` | Owner sign-off after above |

## Recommended next engineering slices

1. **FND-136 trusted writer** — shipped on branch `cursor/fnd-136-trusted-approval-writer-7751` (`POST …/conditional-approval-history`, `ArchLucidConditionalApprovalWriter` role). Merge before owner closeout.
2. **FND-140 product receipts** — FND-138/139 receipt CLI + CI oracle compare (`fnd140-conditional-receipt/`); owner-pinned promotion baselines and full SQL/dispatcher pipeline receipts still open per `FND140_CONDITIONAL_RISK_ACCEPTANCE.md`.
3. **Backlog closure** — after owner accepts evidence, mark this closeout **closed** and remove the FND-137 row from `ACTIVE_TECHNICAL_BACKLOG.md` (row text refreshed slice 20; row remains open until gates pass).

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