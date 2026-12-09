# FND-139 — engineering closeout (closed; GTM notices remainder)

**Status:** Engineering scope **closed (2026-12-08, owner sign-off).** ACTIVE Critical table row removed (2026-12-09; stale duplicate reconciled). Durable reconsideration episodes, read API, risk-exception UI/export parity, and finding-inspect disposition suppression UX aligned with FND-138 lifecycle outcomes.

## Verified engineering scope

| Area | Evidence |
| --- | --- |
| Episodes | Migration **458**, `ConditionalRiskAcceptancePostSelectionLifecycleService` |
| Read API / UI | `GET …/conditional-lifecycle`, `ConditionalRiskAcceptanceLifecyclePanel`, inspect suppression callout |
| Export | `formatConditionalRiskAcceptanceLifecycleExport` |
| CI | `.github/workflows/fnd138-139-lifecycle.yml` |
| Slice doc | `docs/assurance/FND138_139_ENGINEERING_SLICE.md` |

## Owner remainder (GTM)

| Item | Tracking |
| --- | --- |
| Authorized customer notice send | **G-ASSURANCE-31** |
| Staging promotion + live receipts | **G-ASSURANCE-46** |

## Commands (local regression)

```bash
cd archlucid-ui && npm exec vitest run src/lib/findings/conditional-risk-acceptance-disposition-suppression.test.ts
bash scripts/assurance/fnd140_regression.sh
```