> **Scope:** Default-off SQL host registration for selective historical revalidation (FND-108). No production scheduler, public route, or operator registry.

# FND-108 host adapter slice

## Delivered

| Component | Role |
| --- | --- |
| `UnconfiguredHistoricalCampaignAuthority` | Denies defect/archive resolution until a concrete adapter replaces it |
| `DenyRecordedReplayAuthority` | Denies recorded replay report authorization by default |
| `HistoricalRevalidationServiceRegistrar` | Registers coordinator, replay worker shell, and FND-110 supersession store on the SQL authority pipeline path |

Registration runs from `SqlAuthorityPipelineRepositoryRegistrar` (SQL storage provider only). `RecordedHistoricalReplay` is constructed with an empty approved-image catalog so no image id can pass validation until operators configure catalogs separately.

## Remaining

- Replace `UnconfiguredHistoricalCampaignAuthority` with a host adapter backed by authorized defect registry, retention grants, corrected images, and archive write entitlement.
- Feature-flagged enablement and internal operator entry points (still no customer automation).
- Hosted selective replay verification with approved recipes (existing test fixtures).

## Focused verification

```powershell
dotnet test ArchLucid.Host.Composition.Tests/ArchLucid.Host.Composition.Tests.csproj -c Release --filter FullyQualifiedName~StorageProviderRegistrationParityTests
dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj -c Release --filter FullyQualifiedName~HistoricalCampaignCoordinatorTests
```