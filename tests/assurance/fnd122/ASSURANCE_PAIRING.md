# FND-122 assurance pairing

Maps pinned JSON ids to executable harnesses (offline only — not production custodian provisioning).

## `rollback-readiness-negative-controls.json`

| Control id | Harness |
| --- | --- |
| `preflight-pass-without-signed-rehearsal` | `OperationalPlanTimingRollbackHonestyFixtureTests` (+ `OperationalPlanPreflight` / `RemediationTimingReadiness`) |
| `signed-rehearsal-supplies-execution-readiness` | Honesty predicate only (`OperationalPlanTimingRollbackHonestyFixtureTests`) |

## `rollback-readiness-evaluator-cases.json`

| Case id | Variant | Primary regression |
| --- | --- | --- |
| `receipt-one-tick-before-expiry` | `one-tick-before` | `Fnd122RollbackReadinessOracleHarnessTests` |
| `receipt-at-expiry-instant` | `at-expiry` | `Fnd122RollbackReadinessOracleHarnessTests` |
| `borrowed-target-receipt` | `wrong-target` | `Fnd122RollbackReadinessOracleHarnessTests` |
| `borrowed-pattern-receipt` | `wrong-pattern` | `Fnd122RollbackReadinessOracleHarnessTests` |
| `borrowed-project-receipt` | `wrong-project` | `Fnd122RollbackReadinessOracleHarnessTests` |
| `future-dated-rehearsal-proof` | `future-proof` | `Fnd122RollbackReadinessOracleHarnessTests` |
| `missing-rollback-proof` | `missing-proof` | `Fnd122RollbackReadinessOracleHarnessTests` |

## `operational-plan-preflight-oracle-cases.json`

| Case id | Harness |
| --- | --- |
| `complete-dossier-ready-for-review` | `Fnd122OperationalPlanPreflightOracleHarnessTests` |
| `failed-finish-recovery-blocks` | `Fnd122OperationalPlanPreflightOracleHarnessTests` |
| `later-stage-freeze-with-incomplete-impact` | `Fnd122OperationalPlanPreflightOracleHarnessTests` |
| `missing-later-stage-assessment` | `Fnd122OperationalPlanPreflightOracleHarnessTests` |
| `expired-checkpoint-receipt` | `Fnd122OperationalPlanPreflightOracleHarnessTests` |

## `operational-plan-approval-scenarios.json`

| Scenario id | Harness |
| --- | --- |
| `current` | `SignedReviewedOperationalPlanSourceTests.Approval_route_commits_only_a_current_independent_signed_review` (+ disposable SQL) |
| `withdrawn-after-audit` | same |
| `expired-after-audit` | same (+ SQL row for `expired-after-audit`) |
| `expired-before-review` | same (HTTP only) |
| `plan-owner` | same (+ SQL row for `plan-owner`) |

Catalog guard: `Fnd122OperationalPlanApprovalScenarioHarnessTests`

## Mounted / HTTP

| Scenario | Test |
| --- | --- |
| Signed rehearsal spool → instance detail `timingAdvisory` | `Fnd122RemediationInstanceTimingAdvisoryHttpTests.Mounted_instance_detail_projects_signed_rehearsal_readiness` |
| Expired rehearsal withholds readiness, keeps recommendation | `Fnd122RemediationInstanceTimingAdvisoryHttpTests.Mounted_expired_rehearsal_withholds_timing_readiness_on_instance_detail` |
| Borrowed-instance spool file | `Fnd122RemediationInstanceTimingAdvisoryHttpTests.Borrowed_instance_rehearsal_file_does_not_establish_readiness` |
| Foreign-project spool file | `Fnd122RemediationInstanceTimingAdvisoryHttpTests.Foreign_project_rehearsal_file_does_not_establish_readiness` |

## Workflow

- `.github/workflows/fnd122-offline-assurance.yml`
- `.github/workflows/pr-operational-plan-review.yml` (preflight + signed approval + disposable SQL)