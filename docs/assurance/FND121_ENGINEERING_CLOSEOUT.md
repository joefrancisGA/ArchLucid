> **Scope:** Engineering closeout for delivered FND-121 portfolio uncertainty and workbench slices on `master`; not hosted staging acceptance, execution authorization, or FND-122 approval paths.

# FND-121 — engineering closeout (2026-12-07)

**Status:** Engineering tracking **closed**. Portfolio uncertainty remains **advisory only** (`AuthorizesExecution` false everywhere). **FND-122** owns execution approval and rollback gates.

## Verified engineering scope

| Slice | Evidence |
| --- | --- |
| Solver | `BoundedRemediationPortfolioOptimizer.OptimizeUnderUncertainty`, `PortfolioUncertainty` contracts |
| FND-120 policy capture | Pinned service policies in reviewed capture; tamper and drift fail closed (`RemediationPortfolioUncertaintyTests`) |
| JSON uncertainty oracle | `tests/assurance/fnd121/uncertainty-oracle-cases.json` (six cases) + `Fnd121UncertaintyOracleHarnessTests` |
| Oracle ↔ mounted pairing | [SQL_PAIRING.md](../../tests/assurance/fnd121/SQL_PAIRING.md) |
| JSON smoke | `scripts/tests/test_fnd121_uncertainty_oracle_smoke.py` |
| Broader unit regression | `RemediationPortfolioUncertaintyTests` (exhaustive Pareto oracle, freezes, compensators, search limits) |
| Mounted workbench HTTP | `RemediationPortfolioWorkbenchHttpTests.Mounted_workbench_requires_the_current_signed_review_and_live_policy` (in `fnd121-offline-assurance.yml`) |
| Signed reviewed capture consumer | `SignedReviewedPortfolioReportTests`, `SignedReviewedPortfolioWorkbenchSourceTests` |
| SecureNow workbench UI | `RemediationWorkbenchClient` advisory panel, `ReviewedPortfolioReportPanel` + Vitest contract tests |
| PR assurance | `.github/workflows/fnd121-offline-assurance.yml` ([#10034](https://github.com/joefrancisGA/ArchLucid/pull/10034), [#10040](https://github.com/joefrancisGA/ArchLucid/pull/10040)) |
| Architecture | [REMEDIATION_PORTFOLIO_OPTIMIZATION.md](../architecture/REMEDIATION_PORTFOLIO_OPTIMIZATION.md) §10, [FND121 workbench advisory](FND121_WORKBENCH_ADVISORY.md) |

## Explicitly not closed here

| Follow-up | Tracking |
| --- | --- |
| Hosted staging acceptance of reviewed-portfolio workbench on a pinned build | Owner procedure in [FND121 workbench advisory](FND121_WORKBENCH_ADVISORY.md#hosted-staging-acceptance) — not an engineering backlog row |
| Universal small-case / historical scenario coverage | Future assurance expansion if product scope reopens; not required for this closeout |
| Production provisioned review signer + spool | Operator configuration per workbench advisory; no customer-environment mutation authorized |

## Commands (local regression)

```bash
python3 scripts/tests/test_fnd121_uncertainty_oracle_smoke.py
export PATH="$HOME/.dotnet:$PATH"
dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj -c Release \
  --filter 'FullyQualifiedName~Fnd121UncertaintyOracleHarnessTests'
dotnet test ArchLucid.Api.Tests/ArchLucid.Api.Tests.csproj -c Release \
  --filter 'FullyQualifiedName~RemediationPortfolioWorkbenchHttpTests.Mounted_workbench_requires_the_current_signed_review_and_live_policy'
dotnet test ArchLucid.Api.Tests/ArchLucid.Api.Tests.csproj -c Release \
  --filter 'FullyQualifiedName~SignedReviewedPortfolioReportTests'
cd archlucid-ui && npm run test -- --run src/app/\(operator\)/governance/infrastructure/remediation/ReviewedPortfolioReportPanel.test.tsx
```