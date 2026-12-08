# FND-140 SQL pipeline integration slice

**Status:** Engineering evidence for **FND-136 writer → FND-137 index** on disposable SQL (not a promotion receipt).

## Scope

| Step | Component |
| --- | --- |
| Migrations | `450`/`451`/`457`/`456` on disposable SQL Server |
| Append | `SqlRiskExceptionConditionalApprovalWriter` |
| Read | `SqlRiskExceptionRepository` conditional approval reader |
| Index | `SqlConditionalRiskAcceptanceRevalidationIndexStore` |
| Handoff | `ConditionalRiskAcceptanceRevalidationIndexMaintainer` + `RiskExceptionConditionalApprovalRecordedPublisher` |

## Regression

```bash
export ARCHLUCID_SQL_TEST='Server=...'
dotnet test ArchLucid.Persistence.Tests/ArchLucid.Persistence.Tests.csproj -c Release \
  --filter 'FullyQualifiedName~SqlFnd140WriterIndexHandoffTests'
```

FND-140 workflow runs this test when disposable SQL is available (same pattern as FND-136).

## Not claimed

- Live disposition **suppression** bits from production waiver APIs
- SecureNow-only SQL or posture pipeline
- Staging writer principal provisioning
- `promotionAuthorized` (harness remains advisory)