# FND-138 — engineering closeout (closed; GTM staging remainder)

**Status:** Engineering scope **closed (2026-12-08, owner sign-off).** ACTIVE Critical table row removed (2026-12-09; stale duplicate reconciled). Durable approved-conditions producer, migration **458** lifecycle snapshots, post-selection persistence, product receipt evaluator, and **disposition suppression routing** from lifecycle snapshots into inspect, disposition service, pre-commit gate, and pre-finalize counts.

## Verified engineering scope

| Area | Evidence |
| --- | --- |
| Approved conditions | `ConditionalRiskAcceptanceApprovedConditionsProducer` |
| Lifecycle persistence | Migration **458**, `SqlConditionalRiskAcceptanceLifecycleStore`, `ConditionalRiskAcceptancePostSelectionLifecycleService` |
| Validity evaluation | Public `ConditionalRiskAcceptanceConditionValidity` |
| Disposition suppression | `ConditionalRiskAcceptanceFindingDispositionSuppressionResolver`, `ConditionalRiskAcceptanceDispositionSuppressionGuard`, inspect enricher |
| Product receipt | `ConditionalRiskAcceptanceProductReceiptEvaluator` |
| Tests | `ConditionalRiskAcceptanceDispositionSuppressionTests`, `SqlFnd138139LifecycleStoreTests` |
| Slice doc | `docs/assurance/FND138_139_ENGINEERING_SLICE.md` |

## Owner remainder (GTM)

| Item | Tracking |
| --- | --- |
| Staging promotion + live receipts | **G-ASSURANCE-46** |

## Commands (local regression)

```bash
export PATH="$HOME/.dotnet:$PATH"
dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj -c Release \
  --filter 'FullyQualifiedName~ConditionalRiskAcceptance|FullyQualifiedName~ConditionalRiskAcceptanceDispositionSuppression'
bash scripts/assurance/fnd140_regression.sh
```