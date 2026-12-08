# FND-138 — engineering closeout (delivered slice; GTM remainders)

**Status:** Engineering slice **delivered** on branch `cursor/fnd-138-139-lifecycle-7751`. Durable approved-conditions producer, migration **458** lifecycle snapshots, post-selection persistence, and Application product receipt evaluator. **Not** a full program closeout until owner staging promotion (**G-ASSURANCE-46**) and any required disposition-suppression UX.

## Verified engineering scope

| Area | Evidence |
| --- | --- |
| Approved conditions | `ConditionalRiskAcceptanceApprovedConditionsProducer`, `IConditionalRiskAcceptanceApprovedConditionsProducer` |
| Lifecycle persistence | Migration **458**, `SqlConditionalRiskAcceptanceLifecycleStore`, `ConditionalRiskAcceptancePostSelectionLifecycleService` |
| Validity evaluation | Public `ConditionalRiskAcceptanceConditionValidity` |
| Product receipt | `ConditionalRiskAcceptanceProductReceiptEvaluator` (`ArchLucid.Application/Assurance/Fnd140/`) |
| SQL integration | `SqlFnd138139LifecycleStoreTests` |
| Shared slice doc | `docs/assurance/FND138_139_ENGINEERING_SLICE.md` |

## Explicitly not closed (program / GTM)

| Item | Tracking |
| --- | --- |
| Finding disposition suppression routed from lifecycle snapshots | Follow-on engineering if product UX requires it (see slice doc) |
| Owner staging promotion + live receipts | **G-ASSURANCE-46** |
| Remove **FND-138** row from `ACTIVE_TECHNICAL_BACKLOG.md` | Owner sign-off after GTM acceptance |

## Commands (local regression)

```bash
export PATH="$HOME/.dotnet:$PATH"
dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj -c Release \
  --filter 'FullyQualifiedName~ConditionalRiskAcceptance'
dotnet test ArchLucid.Persistence.Tests/ArchLucid.Persistence.Tests.csproj -c Release \
  --filter 'FullyQualifiedName~SqlFnd138139LifecycleStoreTests'
bash scripts/assurance/fnd140_regression.sh
python3 scripts/tests/test_fnd138_139_closeout_doc_smoke.py
```