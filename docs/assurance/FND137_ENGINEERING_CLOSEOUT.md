# FND-137 — engineering closeout (closed — owner remainder on GTM)

**Status:** Engineering slice **delivered on `master`**. Active tech backlog row **removed** (2026-12-08). Owner staging writer + live handoff → **[G-OPS-29](../go-to-market/GTM_BACKLOG.md#engineering-adjacent-items-requiring-owner--human-execution)**. FND-140 promotion/evidence acceptance → **[G-ASSURANCE-46](../go-to-market/GTM_BACKLOG.md#engineering-adjacent-items-requiring-owner--human-execution)**. Product materiality/notices remain **FND-138** / **FND-139**.

## Verified engineering scope

| Area | Evidence |
| --- | --- |
| Selector + coordinator | `ConditionalRiskAcceptanceRevalidationSelector`, `ConditionalRiskAcceptanceRevalidationCoordinator` |
| SQL index | Migration **456**, `SqlConditionalRiskAcceptanceRevalidationIndexStore` |
| Event producers | Inventory, finding, policy, run severity, audit control eval, clock checkpoint |
| FND-136 handoff | `IRiskExceptionConditionalApprovalRecordedListener`, `RiskExceptionConditionalApprovalRecordedPublisher` |
| FND-138 preview | `ConditionalRiskAcceptanceObservedEvidenceProducer`, `ConditionalRiskAcceptanceRevalidationPostSelectionEvaluator` |
| CI | `.github/workflows/fnd137-revalidation-selection.yml`, offline FND-140 harness |
| Unit tests | `FullyQualifiedName~ConditionalRiskAcceptance` (**36+** on latest slice) |

## Owner remainder (not engineering backlog)

| Item | GTM |
| --- | --- |
| Staging writer principal + live `PublishRecordedAsync` | **G-OPS-29** |
| Accept FND-140 offline evidence + staging promotion | **G-ASSURANCE-46** |

## FND-136 writer handoff (required before live close)

After the **trusted** elevated role persists a row to `dbo.RiskExceptionConditionalApprovals` (ArchLucidApp runtime INSERT remains denied):

1. Resolve `ProjectScopeKey` for the waiver scope.
2. Call `RiskExceptionConditionalApprovalRecordedPublisher.PublishRecordedAsync(scope, riskExceptionId, findingId)`.
3. Subsequent change events flow through `ConditionalRiskAcceptanceRevalidationListener` hooks.

See `RiskExceptionConditionalApprovalRecordedPublisherIntegrationTests` and FND-136 backlog for durable append authority.