# FND-109 5c — customer-specific materiality criteria (hook points)

**Scope:** Documentation only. Owner/governance supplies authorized criteria implementations; engineering does not replace `DefaultHistoricalFindingMaterialityCriteria` in agent batches.

## Extension seam

| Artifact | Role |
| --- | --- |
| `IHistoricalFindingMaterialityCriteria` | Versioned contract (`CriteriaVersion`, `RequiresHumanAdjudication`) |
| `DefaultHistoricalFindingMaterialityCriteria` | Conservative shipped default (FND-109 **5a–5b**) |
| `HistoricalFindingMaterialityAdjudicationGate` | Consumes criteria before notice preview |
| `HistoricalCorrectionMaterialityAssessment.Assess` | Optional `criteria` parameter (defaults to conservative implementation) |

## Authorized override path (owner)

1. Implement `IHistoricalFindingMaterialityCriteria` in a **governance-approved** assembly or configuration-bound type (not ad-hoc agent edits to the default class).
2. Register the implementation through the historical campaign / coordinator DI path when **5c** authorization exists (today: offline tests only pass explicit `criteria` into `Assess`).
3. Record `CriteriaVersion` on assessment results for audit and notice preview deduplication.

## Out of scope for engineering batches

- Live adjudication UI (**5d**).
- Automatic substitution of tenant-specific criteria without owner sign-off.
- Customer notice delivery (**FND-111 4c**).

## Verification

```bash
dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj -c Release \
  --filter 'FullyQualifiedName~HistoricalFindingMaterialityTests'
```