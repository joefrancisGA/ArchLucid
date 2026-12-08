# FND-136 — engineering closeout (2026-12-08)

**Status:** Engineering tracking **closed** for evidence-bound **conditional risk acceptance baseline**: versioned approval basis contract, append-only SQL history with read-only app role, read projection through governance services/API, and evaluator mapping seam. **Trusted approval publisher activation, coverage/suppression routing, and product receipts** continue on **FND-137–140** and owner execution; append remains **DENY** for `ArchLucidApp` until a separate authorized writer principal is provisioned.

## Verified engineering scope

| Slice | Evidence |
| --- | --- |
| Basis contract | `RiskExceptionConditionalApprovalBasis` |
| Append-only SQL | `RiskExceptionConditionalApprovals`, migrations `450`/`451`, `ArchLucid.sql` |
| Persistence read | `IRiskExceptionConditionalApprovalReader`, `ConditionalApprovalBasisCodec`, `SqlRiskExceptionRepository` |
| Host wiring | `IRiskExceptionConditionalApprovalReader` registered for SQL + in-memory no-op |
| Application projection | `RiskExceptionConditionalApprovalHistoryMapper`, `RiskExceptionService.GetConditionalApprovalHistoryAsync` |
| API read | `GET …/risk-exceptions/{id}/conditional-approval-history` → `RiskExceptionConditionalApprovalHistoryView` |
| Continuing applicability seam | `ConditionalRiskAcceptance` + mapper to evaluator `Basis` (no suppression change) |
| Regression | `ConditionalApprovalBasisCodecTests`, `RiskExceptionConditionalApprovalSqlTests`, `RiskExceptionConditionalApprovalHistoryTests`, `.github/workflows/fnd136-conditional-approval-history.yml` |
| Python smoke | `scripts/tests/test_fnd136_closeout_doc_smoke.py` |

## Behavioral honesty

- Recorded basis is **not** current coverage; finding disposition and waiver status are unchanged.
- Legacy waivers remain without conditional basis until an authorized publisher appends history.
- Latest unreadable revision yields **Unverified**; older revisions are not used as fallback.
- Normal application roles cannot insert/update/delete approval history rows.

## Explicitly not closed here

| Follow-up | Tracking |
| --- | --- |
| Authorized approval publisher principal, audit-bound append, suppression/dispatcher routing | **FND-137–139** engineering; **FND-140** assurance receipts |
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