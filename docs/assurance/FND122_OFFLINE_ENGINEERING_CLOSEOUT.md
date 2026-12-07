# FND-122 — offline engineering closeout (2026-12-07)

**Status:** **Offline assurance slice closed** for the pinned JSON oracles, catalog guards, and mounted HTTP negatives below. The **FND-122** backlog row **remains open** for production custodian/spool, live rehearsal producers, emergency grant wiring, and operator UI.

## Verified offline scope

| Slice | Evidence |
| --- | --- |
| Rollback honesty + evaluator oracle | `rollback-readiness-negative-controls.json`, `rollback-readiness-evaluator-cases.json`, `Fnd122RollbackReadinessOracleHarnessTests`, `OperationalPlanTimingRollbackHonestyFixtureTests` |
| Preflight oracle | `operational-plan-preflight-oracle-cases.json`, `Fnd122OperationalPlanPreflightOracleHarnessTests` |
| Approval matrix | `operational-plan-approval-scenarios.json` (seven scenarios), `SignedReviewedOperationalPlanSourceTests.ApprovalHttp`, disposable SQL in `ApprovalSql.cs` |
| Host review defects | `host-review-authority-defects.json`, `Fnd122HostOperationalPlanReviewDefectHarnessTests` |
| Timing advisory mount | `Fnd122RemediationInstanceTimingAdvisoryHttpTests`, `SignedRemediationTimingAdvisoryReaderTests` |
| Atomic commit pairing | `RemediationInstanceServiceTests.ApproveAsync_failed_atomic_commit_leaves_no_approval_or_evidence` (not HTTP — avoids 500 on stale rowversion) |
| Pairing + smoke | `ASSURANCE_PAIRING.md`, `scripts/tests/test_fnd122_rollback_honesty_smoke.py` |
| CI | `.github/workflows/fnd122-offline-assurance.yml`, `pr-operational-plan-review.yml` |
| Architecture | [FND122 operational plan preflight](../architecture/FND122_OPERATIONAL_PLAN_PREFLIGHT.md), [FND122 operational plan review](../architecture/FND122_OPERATIONAL_PLAN_REVIEW.md) |
| Delivery | [#10049](https://github.com/joefrancisGA/ArchLucid/pull/10049) (merged to `master`) |

## Explicitly not closed here

| Follow-up | Tracking |
| --- | --- |
| Production `ReviewedOperationalPlans` + rollback rehearsal spool/custodian | Operator / platform provisioning |
| Live cloud rollback rehearsal producer | Environment integration |
| Emergency grant on signed plans + emergency approve HTTP body | Product/API follow-up |
| Operator UI for operational plan review surfaces | Product/UI batch |
| Full portfolio multi-step approval bypass matrix | Future assurance if scope reopens |
| Backlog row removal | Owner agrees delivered engineering vs. remaining infra/UI |

## Commands (local regression)

```bash
python3 scripts/tests/test_fnd122_rollback_honesty_smoke.py
export PATH="$HOME/.dotnet:$PATH"
dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj -c Release \
  --filter 'FullyQualifiedName~Fnd122RollbackReadinessOracleHarnessTests|FullyQualifiedName~Fnd122OperationalPlanPreflightOracleHarnessTests|FullyQualifiedName~OperationalPlanTimingRollbackHonestyFixtureTests|FullyQualifiedName~RemediationInstanceServiceTests.ApproveAsync_failed_atomic_commit'
dotnet test ArchLucid.Api.Tests/ArchLucid.Api.Tests.csproj -c Release \
  --filter 'FullyQualifiedName~Fnd122OperationalPlanApprovalScenarioHarnessTests|FullyQualifiedName~Fnd122HostOperationalPlanReviewDefectHarnessTests|FullyQualifiedName~SignedReviewedOperationalPlanSourceTests.Approval_route|FullyQualifiedName~Fnd122RemediationInstanceTimingAdvisoryHttpTests'
```