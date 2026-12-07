# FND-121 offline assurance slice

**Status:** Engineering slice — JSON-pinned `OptimizeUnderUncertainty` outcomes with **pinned FND-120 policy capture** in the authorized review model. Does **not** close the active **FND-121** backlog row (full optimizer integration, mounted workbench SQL, and broader scenario assurance remain open).

## Verified offline scope

| Artifact | Role |
| --- | --- |
| `tests/assurance/fnd121/uncertainty-oracle-cases.json` | Six authored cases: search interrupt, policy limits, joint-gap insufficient evidence, freeze/staged rollout, compensating mitigator, downtime infeasibility |
| `tests/assurance/fnd121/SQL_PAIRING.md` | Maps each oracle `id` to `Fnd121UncertaintyOracleHarnessTests` and mounted HTTP workbench tests |
| `scripts/tests/test_fnd121_uncertainty_oracle_smoke.py` | JSON schema + pairing-doc presence guard |
| `Fnd121UncertaintyOracleHarnessTests` | Loads all cases and asserts verdict, recommendation, bindings, and exclusions |
| `.github/workflows/fnd121-offline-assurance.yml` | PR gate: oracle harness + selected policy-tamper and pin-waiver unit tests |
| `RemediationPortfolioUncertaintyTests` | Broader behavioral regression (correlated failures, freezes, compensators, exhaustive oracles) |

Mounted HTTP workbench and signed reviewed-portfolio spool cases live under `RemediationPortfolioWorkbenchHttpTests` and `SignedReviewedPortfolioReportTests` (disposable SQL / synthetic spool).

## Local regression

```bash
export PATH="$HOME/.dotnet:$PATH"
dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj -c Release \
  --filter 'FullyQualifiedName~Fnd121UncertaintyOracleHarnessTests'
```

## Remaining (active backlog row)

- Broader independently verified small cases and negative controls beyond the JSON oracle
- Mounted SQL / HTTP receipts for the SecureNow reviewed-portfolio workbench path
- Full portfolio optimizer integration claims on staging (advisory only; never authorizes execution)