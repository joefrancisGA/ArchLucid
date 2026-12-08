> **Scope:** Index of verified FND-122 offline assurance deliverables and workflows; not operator UI, production custodian rollout, or live rehearsal producers.

# FND-122 offline assurance slice

Delivered offline assurance is recorded in [FND-122 engineering closeout](FND122_ENGINEERING_CLOSEOUT.md). The [active backlog](../ACTIVE_TECHNICAL_BACKLOG.md) row stays open only for production custodian activation, live rehearsal producers, and remaining mounted operator surfaces.

## Verified offline scope

| Artifact | Role |
| --- | --- |
| `tests/assurance/fnd122/rollback-readiness-negative-controls.json` | Honesty predicate + preflight-without-rehearsal control |
| `tests/assurance/fnd122/rollback-readiness-evaluator-cases.json` | Seven pinned `RemediationTimingReadiness.Evaluate` cases |
| `tests/assurance/fnd122/operational-plan-preflight-oracle-cases.json` | Five pinned `OperationalPlanPreflight` cases |
| `tests/assurance/fnd122/operational-plan-approval-scenarios.json` | Seven mounted approval-route scenario expectations |
| `tests/assurance/fnd122/host-review-authority-defects.json` | Seven host-review authority defect ids |
| `tests/assurance/fnd122/ASSURANCE_PAIRING.md` | JSON id ↔ harness ↔ HTTP mount pairing |
| `scripts/tests/test_fnd122_rollback_honesty_smoke.py` | Schema + pairing-doc guard |
| `OperationalPlanPreflightTests` / `OperationalPlanTimingRollbackHonestyFixtureTests` | Plan preflight + dossier recovery honesty |
| `Fnd122RollbackReadinessOracleHarnessTests` | JSON evaluator oracle |
| `Fnd122OperationalPlanPreflightOracleHarnessTests` | JSON preflight oracle |
| `Fnd122OperationalPlanApprovalScenarioHarnessTests` | Approval catalog ↔ HTTP inline-data guard |
| `Fnd122HostOperationalPlanReviewDefectHarnessTests` | Host defect catalog ↔ `HostOperationalPlanReviewAuthorityTests` guard |
| `RemediationTimingReadinessTests` | Broader timing / expiry / async read regression |
| `SignedRemediationTimingAdvisoryReaderTests` | Signed spool adapter negatives |
| `Fnd122RemediationInstanceTimingAdvisoryHttpTests` | Instance detail HTTP projects spool readiness |
| `SignedReviewedOperationalPlanSourceTests` + `pr-operational-plan-review.yml` | Advisory approval + disposable SQL |
| `.github/workflows/fnd122-offline-assurance.yml` | PR gate for rollback honesty + mounted timing |
| `.github/workflows/pr-operational-plan-review.yml` | Signed plan approval + disposable SQL on FND-122 paths |
| `fnd-assurance-manual-slice-catalog.yml` → `fnd-122-operational-plan-review-workflow` | Operator dispatch commands (no secrets) |
| `scripts/tests/test_fnd122_operational_plan_workflow_paths_ratchet.py` | Guards `pr-operational-plan-review.yml` `tests/assurance/fnd122/**` path |

## Local regression

```bash
python3 scripts/tests/test_fnd122_rollback_honesty_smoke.py
export PATH="$HOME/.dotnet:$PATH"
dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj -c Release \
  --filter 'FullyQualifiedName~Fnd122RollbackReadinessOracleHarnessTests|FullyQualifiedName~OperationalPlanTimingRollbackHonestyFixtureTests'
dotnet test ArchLucid.Api.Tests/ArchLucid.Api.Tests.csproj -c Release \
  --filter 'FullyQualifiedName~Fnd122RemediationInstanceTimingAdvisoryHttpTests|FullyQualifiedName~SignedRemediationTimingAdvisoryReaderTests'
```