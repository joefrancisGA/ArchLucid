# FND-120 offline assurance slice

**Status:** Absorbed into [FND-120 engineering closeout](FND120_ENGINEERING_CLOSEOUT.md) (2026-12-07). This file remains the index for the JSON oracle and workflow paths.

## Verified offline scope

| Artifact | Role |
| --- | --- |
| `tests/assurance/fnd120/policy-evaluator-oracle-cases.json` | Nine independently authored cases pin `OperationalSafetyPolicyRules.Resolve` + `OperationalSafetyPolicyEvaluator.Evaluate` outcomes |
| `Fnd120PolicyOracleHarnessTests` | Loads the fixture from repo root (same discovery pattern as FND-119) |
| `.github/workflows/fnd120-offline-assurance.yml` | PR gate: oracle harness + `OperationalSafetyPolicyRulesTests` |
| `Fnd118DependencyCoverageSqlIntegrationTests` | Mounted HTTP policy appendix checks on **Architecture** and **SecureNow inventory** coverage |

Settings PUT revision, transactional audit, and the disposable-SQL settings receipt are documented in [FND120 governed operational safety](../architecture/FND120_GOVERNED_OPERATIONAL_SAFETY.md#verified-mounted-closeout).

## Local regression

```bash
export PATH="$HOME/.dotnet:$PATH"
dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj -c Release \
  --filter 'FullyQualifiedName~Fnd120PolicyOracleHarnessTests|FullyQualifiedName~OperationalSafetyPolicyRulesTests'
```