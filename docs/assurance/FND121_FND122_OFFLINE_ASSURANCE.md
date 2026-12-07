# FND-121 / FND-122 — offline assurance and mounted read pins

Engineering closeout for delivered agent scope: [FND121_FND122_ENGINEERING_CLOSEOUT.md](FND121_FND122_ENGINEERING_CLOSEOUT.md). Owner remainder: **G-ASSURANCE-22** / **G-ASSURANCE-23**.

## FND-121 — pinned uncertainty oracle

| Artifact | Role |
| --- | --- |
| [`tests/assurance/fnd121/uncertainty-oracle-cases.json`](../../tests/assurance/fnd121/uncertainty-oracle-cases.json) | Independently authored scenarios (search interrupt, mandatory insufficient evidence, partial failover gap, work-limit interrupt) |
| `Fnd121UncertaintyOracleHarnessTests` | Replays every JSON case against `OptimizeUnderUncertainty` |

Workbench staging acceptance: [FND121_WORKBENCH_ADVISORY.md](FND121_WORKBENCH_ADVISORY.md) → **G-ASSURANCE-22**.

## FND-122 — rollback readiness and mounted read

| Artifact | Role |
| --- | --- |
| [`tests/assurance/fnd122/rollback-readiness-negative-controls.json`](../../tests/assurance/fnd122/rollback-readiness-negative-controls.json) | Dossier recovery vs signed rehearsal honesty |
| `OperationalPlanTimingRollbackHonestyFixtureTests` | Preflight and timing readiness negative controls |
| [FND122 operational plan preflight](../architecture/FND122_OPERATIONAL_PLAN_PREFLIGHT.md) | Read-only preflight slice |
| `RemediationInstanceTimingAdvisoryMountTests` | Instance query + `SignedRemediationTimingAdvisoryReader` on administrator spool |
| `.github/workflows/pr-operational-plan-review.yml` | Operational plan review on applicable PR paths |

Custodian rehearsal issuance and execution approval: [REMEDIATION_ADVISORY_EVIDENCE_MOUNT_REVIEW.md](REMEDIATION_ADVISORY_EVIDENCE_MOUNT_REVIEW.md) → **G-ASSURANCE-23**.

## CI

[`.github/workflows/fnd121-fnd122-offline-assurance.yml`](../../.github/workflows/fnd121-fnd122-offline-assurance.yml)

## Local verification

```bash
export PATH="$HOME/.dotnet:$PATH"
dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj -c Release \
  --filter 'FullyQualifiedName~Fnd121UncertaintyOracleHarnessTests|FullyQualifiedName~OperationalPlanTimingRollbackHonestyFixtureTests'
dotnet test ArchLucid.Api.Tests/ArchLucid.Api.Tests.csproj -c Release \
  --filter FullyQualifiedName~RemediationInstanceTimingAdvisoryMountTests
```