# FND-138 / FND-139 — product lifecycle engineering slice

**Status:** Durable lifecycle + reconsideration episodes on the FND-137 post-selection path; product receipt evaluator mounted in `ArchLucid.Application`; read API + UI/export parity slice.

## Delivered

| ID | Component |
| --- | --- |
| **FND-138** | `IConditionalRiskAcceptanceApprovedConditionsProducer`, SQL migration **458** lifecycle snapshots, `ConditionalRiskAcceptancePostSelectionLifecycleService`, public `ConditionalRiskAcceptanceConditionValidity`, `ConditionalRiskAcceptanceProductReceiptEvaluator` |
| **FND-139** | Durable reconsideration episodes + notice **intent** obligations (no customer delivery), escalation timestamp on re-opened reviews |
| **Shared** | `GET /v1/governance/risk-exceptions/{id}/conditional-lifecycle`, `ConditionalRiskAcceptanceLifecyclePanel` on `RiskExceptionsTable`, `formatConditionalRiskAcceptanceLifecycleExport` |

## Not claimed

- Live customer notice send (**G-ASSURANCE-31** / owner)
- Staging promotion receipts (**G-ASSURANCE-46**)

## Disposition suppression (delivered)

- Inspect enricher + `FindingInspectResponse` suppression fields
- `FindingDispositionService` guard (remediated / rejected-as-NA allowed)
- Pre-finalize severity counts and pre-commit gate exclude lifecycle-suppressed findings

## Verification

```bash
export PATH="$HOME/.dotnet:$PATH"
dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj -c Release \
  --filter 'FullyQualifiedName~ConditionalRiskAcceptance'
dotnet test ArchLucid.Persistence.Tests/ArchLucid.Persistence.Tests.csproj -c Release \
  --filter 'FullyQualifiedName~SqlFnd138139LifecycleStoreTests'
bash scripts/assurance/fnd140_regression.sh
cd archlucid-ui && npm exec vitest run src/lib/governance/format-conditional-risk-acceptance-lifecycle.test.ts
python3 scripts/tests/test_fnd138_139_closeout_doc_smoke.py
```