> **Scope:** Deterministic offline correction materiality, supersession status projection, and notice triage. No customer delivery, production authority adapter, or API/UI mounting.

# FND-109, FND-110, FND-111 — correction chain engineering slice

## Delivered

| ID | Engineering slice | Canonical types |
| --- | --- | --- |
| **FND-109** | Per-finding semantic comparison (`HistoricalFindingMateriality`, `HistoricalFindingComparisonReport`) plus campaign rollup (`HistoricalFindingMaterialityRollup`) | `ArchLucid.Application/Analysis/HistoricalRevalidation/` |
| **FND-110** | Append-only supersession row and read-side original versus corrected display (`AssessmentCorrectionSupersession`, `AssessmentCorrectionStatusProjection`) | `ArchLucid.Core` + `ArchLucid.Application` |
| **FND-111** | Offline notice preview and distinct-scope deduplication (`HistoricalCorrectionNoticePreview`) | `ArchLucid.Application` |

Verified revalidation campaigns (**FND-108**) remain separate. A verified replay alone does not establish notice delivery or authoritative supersession.

## Focused verification

```powershell
dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj -c Release --filter "FullyQualifiedName~HistoricalFindingMaterialityTests|FullyQualifiedName~HistoricalCorrectionNoticePreviewTests|FullyQualifiedName~AssessmentCorrectionStatusProjectionTests"
```

Python parity for notice triage remains in `scripts/assurance/evaluate_correction_notice.py`.

## Remaining (not closed by this slice)

- **FND-109:** Governed customer-specific materiality criteria and independent human adjudication hooks for consequential uncertainty.
- **FND-110:** UI/export mounting and a live `IHistoricalCampaignAuthority` successor approval source. SQL append + required audit shipped in migration **454**; read API at `GET /v1/operator/assessment-corrections/{originalAssessmentId}` (`AssessmentCorrectionStatusController`).
- **FND-111:** Integration with authorized notification infrastructure, delivery tracking, and obligation records (no live notices from this slice).