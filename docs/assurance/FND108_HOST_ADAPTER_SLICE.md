> **Scope:** Host registration for selective historical revalidation (FND-108). Internal operator defect registry shipped; no production scheduler, public customer route, or full replay/archive authority.

# FND-108 host adapter slice

## Delivered

| Component | Role |
| --- | --- |
| `HistoricalProductDefectRegistry` + system SQL (`009_HistoricalProductDefects.sql`) | Global draft → image binding → confirm workflow |
| `HistoricalProductDefectCampaignAuthority` | Admits campaigns only for **confirmed** defects; maps defect **severity** to campaign **priority** |
| `HistoricalProductDefectReplayImageCatalog` | Loads confirmed defect bindings into the scoped `RecordedHistoricalReplay` approval catalog |
| `HistoricalProductDefectController` | Internal operator routes at `POST/GET /v1/internal/historical-product-defects` |
| `DenyRecordedReplayAuthority` | Denies recorded replay report authorization by default |
| `HistoricalRevalidationServiceRegistrar` | Registers defect store, campaign authority, coordinator, replay worker shell, and FND-110 supersession store |

Registration runs from `SqlAuthorityPipelineRepositoryRegistrar` (SQL storage provider only). Confirmed defect image bindings become approved replay rows for selective revalidation in the current scope.

Focused tests: `HistoricalProductDefectRegistryTests`, `HistoricalProductDefectReplayImageCatalogTests`, disposable SQL `SqlHistoricalProductDefectStoreTests`.

## G-OPS-21 gate (no agent selective-replay expansion)

Hosted selective replay (**2c**) and corrected-output retention (**2b**) stay **owner-blocked** on **[G-OPS-21](../go-to-market/GTM_BACKLOG.md)** / **G-OPS-15** until retention authority exists. Engineering may land test doubles and coordinator fixtures only; do not treat FND-108 adapter registration as production replay enablement. Pointer: [CRITICAL_QUEUE_NEXT_SLICES.md](CRITICAL_QUEUE_NEXT_SLICES.md) §2.

## Remaining

- **Archive retention is deferred (owner decision):** `RetainCorrectedOutputAsync` returns null until FND-096 supplies write entitlement, expiry, and erasure. `HistoricalCampaignExecution` then records `HistoricalEvidenceUnavailable` / `corrected_output_retention_unavailable` and does not report `VerifiedRevalidation`. Replay resolution stays closed for the same reason: a grant is part of that authority.
- Feature-flagged enablement beyond internal operator maintenance routes.
- Hosted selective replay verification with approved recipes (existing test fixtures).
- Disposable SQL verification for `SqlHistoricalProductDefectStore` (in-memory store covered by application tests today).

## Focused verification

```powershell
dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj -c Release --filter FullyQualifiedName~HistoricalProductDefectRegistryTests
dotnet test ArchLucid.Host.Composition.Tests/ArchLucid.Host.Composition.Tests.csproj -c Release --filter FullyQualifiedName~StorageProviderRegistrationParityTests
dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj -c Release --filter FullyQualifiedName~HistoricalCampaignCoordinatorTests
```