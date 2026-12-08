# FND-136 — engineering closeout (2026-12-08)

**Status:** Engineering tracking **closed** for evidence-bound **conditional risk acceptance baseline** (read path, 2026-12-08) plus **trusted writer slice** (POST record + separate SQL principal, this branch). **`ArchLucidApp` remains INSERT-denied**; durable append uses **`ArchLucidConditionalApprovalWriter`** and `ConnectionStrings:ArchLucidConditionalApprovalWriter`. **Coverage/suppression routing and product receipts** continue on **FND-138–140** and owner execution.

## Verified engineering scope

| Slice | Evidence |
| --- | --- |
| Basis contract | `RiskExceptionConditionalApprovalBasis` |
| Append-only SQL | `RiskExceptionConditionalApprovals`, migrations `450`/`451`/`457`, `ArchLucid.sql` |
| Trusted writer | `IRiskExceptionConditionalApprovalWriter`, `SqlRiskExceptionConditionalApprovalWriter`, `RiskExceptionConditionalApprovalRecordingService`, `POST …/conditional-approval-history`, role `ArchLucidConditionalApprovalWriter` |
| Persistence read | `IRiskExceptionConditionalApprovalReader`, `ConditionalApprovalBasisCodec`, `SqlRiskExceptionRepository` |
| Host wiring | `IRiskExceptionConditionalApprovalReader` registered for SQL + in-memory no-op |
| Application projection | `RiskExceptionConditionalApprovalHistoryMapper`, `RiskExceptionService.GetConditionalApprovalHistoryAsync` |
| API read | `GET …/risk-exceptions/{id}/conditional-approval-history` → `RiskExceptionConditionalApprovalHistoryView` |
| Continuing applicability seam | `ConditionalRiskAcceptance` + mapper to evaluator `Basis` (no suppression change) |
| Regression | `ConditionalApprovalBasisCodecTests`, `RiskExceptionConditionalApprovalSqlTests`, `SqlRiskExceptionConditionalApprovalWriterTests`, `RiskExceptionConditionalApprovalHistoryTests`, `RiskExceptionConditionalApprovalRecordingServiceTests`, `.github/workflows/fnd136-conditional-approval-history.yml` |
| Python smoke | `scripts/tests/test_fnd136_closeout_doc_smoke.py` |

## Behavioral honesty

- Recorded basis is **not** current coverage; finding disposition and waiver status are unchanged.
- Legacy waivers remain without conditional basis until an authorized publisher appends history.
- Latest unreadable revision yields **Unverified**; older revisions are not used as fallback.
- **`ArchLucidApp`** cannot insert/update/delete approval history rows; writer principal is separate and least-privilege.
- In-memory and hosts without `ArchLucidConditionalApprovalWriter` connection string return **503** on POST (unavailable writer).

## Explicitly not closed here

| Follow-up | Tracking |
| --- | --- |
| Suppression/dispatcher routing, revalidation product receipts | **FND-137–140** engineering/assurance; **FND-140** four pipeline receipts |
| Live staffed execution / buyer claims | GTM assurance rows as applicable |

## Commands (local regression)

```bash
python3 scripts/tests/test_fnd136_closeout_doc_smoke.py
export PATH="$HOME/.dotnet:$PATH"
dotnet test ArchLucid.Persistence.Tests/ArchLucid.Persistence.Tests.csproj -c Release \
  --filter 'FullyQualifiedName~ConditionalApprovalBasisCodecTests|FullyQualifiedName~RiskExceptionConditionalApprovalSqlTests'
dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj -c Release \
  --filter 'FullyQualifiedName~RiskExceptionConditionalApprovalHistoryTests|FullyQualifiedName~GovernedExposurePreviewTests'
```