# FND-111 — `HumanAdjudicationPending` notice preview parity

Engineering does **not** send live customer notices. This table pins where **`HumanAdjudicationPending`** blocks **`notice-required`** obligations across C#, Python assurance, and coordinator inputs.

| Surface | Location | When `HumanAdjudicationPending` is true |
| --- | --- | --- |
| **Campaign rollup** | `HistoricalCorrectionMaterialityAssessment.Assess` (`ArchLucid.Application`) | Sets flag on assessment output from pending finding materiality rows. |
| **Distinct preview** | `HistoricalCorrectionNoticePreview.PreviewDistinct` | Collapses grouped keys; obligation downgrades from `NoticeRequired` to blocked preview state (no send). |
| **Legacy preview** | `HistoricalCorrectionNoticePreview.Preview` | Same gate for single-correction preview. |
| **Python mirror** | `scripts/assurance/evaluate_correction_notice.py` — `preview_distinct` / `obligation_for` | `human_adjudication_pending=True` forces non–`notice-required` obligation (matches C#). |
| **Unit regressions** | `HistoricalCorrectionNoticePreviewTests`, `HistoricalFindingMaterialityTests` | Assert adjudication pending suppresses notice-required. |
| **Coordinator guard** | `Fnd111NoLiveCustomerNoticeDeliveryGuardTests` | Scans `HistoricalRevalidation` for live delivery tokens; `Assess` allowed only under HistoricalRevalidation. |

**Owner-only (not agent):** authorized notification infra (**FND-111 4c**), live adjudication UI (**FND-109 5d**).