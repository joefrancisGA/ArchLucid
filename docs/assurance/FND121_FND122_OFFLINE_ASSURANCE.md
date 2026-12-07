# FND-121 / FND-122 — offline assurance slices (agent engineering closeout)

These pins do **not** close the full **FND-121** (uncertainty-aware portfolio optimization) or **FND-122** (operational safety preconditions and execution gates) backlog rows. They record the independently authored offline fixtures and PR workflow that shipped before broader product integration.

## FND-121 — pinned uncertainty oracle

| Artifact | Role |
| --- | --- |
| [`tests/assurance/fnd121/uncertainty-oracle-cases.json`](../../tests/assurance/fnd121/uncertainty-oracle-cases.json) | Conjunctive outage, mandatory closure, and `SearchInterrupted` with `authorizesExecution: false` |
| `Fnd121UncertaintyOracleHarnessTests.Pinned_uncertainty_oracle_matches_optimizer_for_all_independent_cases` | Replays every case in the JSON oracle against `OptimizeUnderUncertainty` |

Advisory workbench behavior, signed reviewed captures, and hosted staging acceptance remain under **[FND121_WORKBENCH_ADVISORY.md](FND121_WORKBENCH_ADVISORY.md)** and ongoing **FND-121** engineering.

## FND-122 — rollback readiness negative controls

| Artifact | Role |
| --- | --- |
| [`tests/assurance/fnd122/rollback-readiness-negative-controls.json`](../../tests/assurance/fnd122/rollback-readiness-negative-controls.json) | Dossier recovery receipts cannot alone establish `TimingAndRollbackReady` |
| `OperationalPlanTimingRollbackHonestyFixtureTests` | Exercises `OperationalPlanTimingRollbackHonesty` against pinned controls |
| [Operational plan preflight doc](../architecture/FND122_OPERATIONAL_PLAN_PREFLIGHT.md) | Preflight and review workflow context |
| `.github/workflows/pr-operational-plan-review.yml` | Operational plan review on applicable PR paths |

| `RemediationInstanceTimingAdvisoryMountTests` | Mounted read: `RemediationInstanceQueryService` surfaces `TimingAdvisory` when `SignedRemediationTimingAdvisoryReader` finds a rehearsal on the administrator spool |

Mounted **custodian issuance** of rehearsals, execution approval gates, and live remediation timing remain open per **[REMEDIATION_ADVISORY_EVIDENCE_MOUNT_REVIEW.md](REMEDIATION_ADVISORY_EVIDENCE_MOUNT_REVIEW.md)**.

## CI

[`.github/workflows/fnd121-fnd122-offline-assurance.yml`](../../.github/workflows/fnd121-fnd122-offline-assurance.yml) runs the pinned fixture tests on the paths above.

## Local verification

```bash
export PATH="$HOME/.dotnet:$PATH"
dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj -c Release \
  --filter 'FullyQualifiedName~Fnd121UncertaintyOracleHarnessTests|FullyQualifiedName~OperationalPlanTimingRollbackHonestyFixtureTests'
dotnet test ArchLucid.Api.Tests/ArchLucid.Api.Tests.csproj -c Release \
  --filter FullyQualifiedName~RemediationInstanceTimingAdvisoryMountTests
```