# FND-118 / FND-119 offline slice (batch 116–131)

## FND-118 — incompleteness honesty

Added `OperationalDependencyCoverageCompletenessHonesty` and report **Interpretation limits** so partial discovery, truncated listings, verified relationships with unknown classes, and missing scoped-absence receipts cannot be read as global or environment-wide completeness.

Focused tests:

- `ArchLucid.Application.Tests/OperationalDependencies/OperationalDependencyCoverageCompletenessHonestyTests.cs`
- Existing `OperationalDependencyCoverageEvaluatorTests` still cover drill-down rules; reports now include the limits block.

## FND-119 — redundant shared network continuity

Offline continuity assurance for redundant shared network attachments (survive one `SharedNetworkDependency` loss, not both):

- `OperationalContinuitySimulationTests.Redundant_shared_network_attachments_survive_one_subnet_loss_but_not_both`
- `SignedOperationalContinuitySourceTests` variants `shared-network-survives` and `shared-network-both-removed`

## FND-119 — continuity JSON oracle (2026-12-07)

`tests/assurance/fnd119/continuity-oracle-cases.json` and `continuity-preview-oracle-cases.json` pin simulation outcomes (redundant paths, cycles, missing receipts, honesty limits) and preview reader behavior (scope mismatch preserves coverage; valid scenario appends modeled continuity) through `Fnd119ContinuityOracleHarnessTests`. PR workflow: `.github/workflows/fnd119-offline-assurance.yml`. Agent closeout: [FND119_ENGINEERING_CLOSEOUT.md](FND119_ENGINEERING_CLOSEOUT.md).

## FND-118 — scoped-absence JSON oracle (2026-12-07)

`tests/assurance/fnd118/scoped-absence-oracle-cases.json` pins trusted absent checks, missing receipts, scope mismatch, and conflicting edge observations through `Fnd118ScopedAbsenceOracleHarnessTests`. PR workflow: `.github/workflows/fnd118-offline-assurance.yml`. Agent closeout: [FND118_ENGINEERING_CLOSEOUT.md](FND118_ENGINEERING_CLOSEOUT.md).

## FND-120 — policy-evaluator JSON oracle (2026-12-07)

`tests/assurance/fnd120/policy-evaluator-oracle-cases.json` pins precedence, schedule infeasibility, nonwaivable rollback, and planning-facts outcomes through `Fnd120PolicyOracleHarnessTests`. PR workflow: `.github/workflows/fnd120-offline-assurance.yml`. Engineering closeout: [FND120_ENGINEERING_CLOSEOUT.md](FND120_ENGINEERING_CLOSEOUT.md) (active **FND-120** row removed).

## Verification

```bash
export PATH="$HOME/.dotnet:$PATH"
dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj -c Release \
  --filter 'FullyQualifiedName~Fnd118ScopedAbsenceOracleHarnessTests|FullyQualifiedName~Fnd119ContinuityOracleHarnessTests|FullyQualifiedName~Fnd120PolicyOracleHarnessTests|FullyQualifiedName~OperationalDependencyCoverageCompletenessHonestyTests|FullyQualifiedName~Redundant_shared_network_attachments'
dotnet test ArchLucid.Api.Tests/ArchLucid.Api.Tests.csproj -c Release \
  --filter 'FullyQualifiedName~SignedOperationalContinuitySourceTests|FullyQualifiedName~OperationalDnsCoverageHttpTests'
```

## Residual risks

- Representative production collection and independently operated trusted scoped-absence collectors remain owner work per [FND118](../architecture/FND118_OPERATIONAL_DEPENDENCY_COVERAGE.md).
- Staged signed continuity with live Azure observations is unchanged; these cases use synthetic spool fixtures only.