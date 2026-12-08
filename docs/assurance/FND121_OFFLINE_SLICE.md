# FND-121 offline assurance slice

**Status:** Absorbed into [FND-121 engineering closeout](FND121_ENGINEERING_CLOSEOUT.md) (2026-12-07).

## Verified offline scope

| Artifact | Role |
| --- | --- |
| `tests/assurance/fnd121/uncertainty-oracle-cases.json` | Six authored cases (search interrupt, policy limits, joint-gap, freeze/staged, compensator, downtime infeasibility) |
| `tests/assurance/fnd121/SQL_PAIRING.md` | Oracle id ↔ harness ↔ mounted HTTP pairing |
| `scripts/tests/test_fnd121_uncertainty_oracle_smoke.py` | JSON schema + pairing-doc guard |
| `Fnd121UncertaintyOracleHarnessTests` | Executes all JSON cases against `OptimizeUnderUncertainty` |
| `.github/workflows/fnd121-offline-assurance.yml` | PR gate: smoke, oracle, focused unit tests, mounted workbench HTTP |
| `RemediationPortfolioUncertaintyTests` | Broader behavioral and exhaustive oracle regression |

## Local regression

```bash
python3 scripts/tests/test_fnd121_uncertainty_oracle_smoke.py
export PATH="$HOME/.dotnet:$PATH"
dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj -c Release \
  --filter 'FullyQualifiedName~Fnd121UncertaintyOracleHarnessTests'
```