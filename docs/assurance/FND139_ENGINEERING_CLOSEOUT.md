# FND-139 — engineering closeout (delivered slice; GTM remainders)

**Status:** Engineering slice **delivered** on branch `cursor/fnd-138-139-lifecycle-7751`. Durable reconsideration episodes, escalation timestamps, notice **intent** obligations (no customer delivery), read API, and UI/export parity on the risk exceptions register. **Not** authorized customer notice delivery.

## Verified engineering scope

| Area | Evidence |
| --- | --- |
| Episodes | `ConditionalRiskAcceptanceReconsiderationEpisode`, migration **458** episodes table |
| Post-selection | `ConditionalRiskAcceptanceReconsiderationPreview`, `ConditionalRiskAcceptancePostSelectionLifecycleService` |
| Read API | `GET /v1/governance/risk-exceptions/{riskExceptionId}/conditional-lifecycle` |
| UI | `ConditionalRiskAcceptanceLifecyclePanel` on `RiskExceptionsTable` |
| Export | `formatConditionalRiskAcceptanceLifecycleExport` + vitest |
| CI | `.github/workflows/fnd138-139-lifecycle.yml` |
| Shared slice doc | `docs/assurance/FND138_139_ENGINEERING_SLICE.md` |

## Explicitly not closed (program / GTM)

| Item | Tracking |
| --- | --- |
| Authorized customer notice send | **G-ASSURANCE-31** |
| Owner staging promotion + live receipts | **G-ASSURANCE-46** |
| Remove **FND-139** row from `ACTIVE_TECHNICAL_BACKLOG.md` | Owner sign-off after GTM acceptance |

## Commands (local regression)

```bash
export PATH="$HOME/.dotnet:$PATH"
dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj -c Release \
  --filter 'FullyQualifiedName~ConditionalRiskAcceptanceReconsideration'
cd archlucid-ui && npm exec vitest run src/lib/governance/format-conditional-risk-acceptance-lifecycle.test.ts
python3 scripts/tests/test_fnd138_139_closeout_doc_smoke.py
```