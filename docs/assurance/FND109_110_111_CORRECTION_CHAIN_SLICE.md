> **Scope:** Deterministic offline correction materiality, supersession status projection, and notice triage. No customer delivery, production authority adapter, or API/UI mounting.

# FND-109, FND-110, FND-111 — correction chain engineering slice

## Delivered

| ID | Engineering slice | Canonical types |
| --- | --- | --- |
| **FND-109** | Per-finding semantic comparison (`HistoricalFindingMateriality`, `HistoricalFindingComparisonReport`), campaign rollup (`HistoricalFindingMaterialityRollup`), governed default criteria (`IHistoricalFindingMaterialityCriteria`, `DefaultHistoricalFindingMaterialityCriteria`), and offline adjudication gate (`HistoricalFindingMaterialityAdjudicationGate`) wired into notice triage (`HistoricalCorrectionNoticePreview`) | `ArchLucid.Application/Analysis/HistoricalRevalidation/` |
| **FND-110** | Append-only supersession row and read-side original versus corrected display (`AssessmentCorrectionSupersession`, `AssessmentCorrectionStatusProjection`) | `ArchLucid.Core` + `ArchLucid.Application` |
| **FND-111** | Offline notice preview and distinct-scope deduplication (`HistoricalCorrectionNoticePreview`) | `ArchLucid.Application` |

Verified revalidation campaigns (**FND-108**) remain separate. A verified replay alone does not establish notice delivery or authoritative supersession.

## Focused verification

```powershell
dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj -c Release --filter "FullyQualifiedName~HistoricalFindingMaterialityTests|FullyQualifiedName~HistoricalCorrectionNoticePreviewTests|FullyQualifiedName~AssessmentCorrectionStatusProjectionTests"
```

Python parity for notice triage remains in `scripts/assurance/evaluate_correction_notice.py`.

## Partial UI and export mount (FND-110 — not row closure)

- **Governance sealed records:** `AssessmentCorrectionStatusPanel` on the signed-records list loads `GET /v1/operator/assessment-corrections/{originalAssessmentId}` through the browser proxy when the operator supplies the original assessment id and pinned descriptor SHA-256.
- **Export:** plain-text `assessment-correction-status.txt` via `formatAssessmentCorrectionStatusExport` — read-only disposition only; explicitly does not send customer notices (**FND-111**).
- **Focused UI regressions:** `parse-assessment-correction-status.test.ts`, `AssessmentCorrectionStatusPanel.test.tsx`.

## Remaining (not closed by this slice)

- **FND-109:** Customer-specific criteria implementations beyond the conservative default, live adjudication workflow mounting, and production authority binding. Offline campaign orchestration: `HistoricalCorrectionMaterialityAssessment` (rollup + gate + notice preview).
- **FND-110:** Automatic binding from sealed manifests and architecture run detail, live `IHistoricalCampaignAuthority` successor approval source, and cross-surface export parity beyond the sealed-records panel. SQL append + required audit shipped in migration **454**; read API at `GET /v1/operator/assessment-corrections/{originalAssessmentId}` (`AssessmentCorrectionStatusController`).
- **FND-111:** Integration with authorized notification infrastructure, delivery tracking, and obligation records (no live notices from this slice).