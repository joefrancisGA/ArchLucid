> **Scope:** Host registration for selective historical revalidation (FND-108). Internal operator defect registry shipped; no production scheduler, public customer route, or full replay/archive authority.

# FND-108 host adapter slice

## Delivered

| Component | Role |
| --- | --- |
| `HistoricalProductDefectRegistry` + system SQL (`009_HistoricalProductDefects.sql`) | Global draft → image binding → confirm workflow |
| `HistoricalProductDefectCampaignAuthority` | Admits campaigns only for **confirmed** defects and the current operator identity |
| `HistoricalProductDefectController` | Internal operator routes at `POST/GET /v1/internal/historical-product-defects` |
| `DenyRecordedReplayAuthority` | Denies recorded replay report authorization by default |
| `HistoricalRevalidationServiceRegistrar` | Registers defect store, campaign authority, coordinator, replay worker shell, and FND-110 supersession store |

Registration runs from `SqlAuthorityPipelineRepositoryRegistrar` (SQL storage provider only). `RecordedHistoricalReplay` is constructed with an empty approved-image catalog so no image id can pass validation until operators configure catalogs separately.

Focused registry and authority tests: `HistoricalProductDefectRegistryTests`.

## Remaining

- Retention grants, corrected replay image resolution, and archive write entitlement on `IHistoricalCampaignAuthority` (authority still returns null for replay/retention paths).
- Feature-flagged enablement beyond internal operator maintenance routes.
- Hosted selective replay verification with approved recipes (existing test fixtures).
- Disposable SQL verification for `SqlHistoricalProductDefectStore` (in-memory store covered by application tests today).

## Focused verification

```powershell
dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj -c Release --filter FullyQualifiedName~HistoricalProductDefectRegistryTests
dotnet test ArchLucid.Host.Composition.Tests/ArchLucid.Host.Composition.Tests.csproj -c Release --filter FullyQualifiedName~StorageProviderRegistrationParityTests
dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj -c Release --filter FullyQualifiedName~HistoricalCampaignCoordinatorTests
```