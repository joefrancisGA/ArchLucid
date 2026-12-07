# FND-121 JSON oracle ↔ mounted HTTP pairing

Cross-reference between portable JSON cases in `uncertainty-oracle-cases.json` and executable mounted gates. Keep semantic coverage aligned when changing `OptimizeUnderUncertainty` or the reviewed-portfolio workbench path.

| Oracle case `id` | JSON harness | Mounted / integration harness |
| --- | --- | --- |
| `conjunctive-mandatory-search-interrupted` | `Fnd121UncertaintyOracleHarnessTests` | Indirect — same solver as workbench advisory (`RemediationPortfolioWorkbenchAdvisory`) |
| `pinned-critical-outage-limit-excludes-pair` | Same harness | Policy drift scenarios in `RemediationPortfolioWorkbenchHttpTests.Mounted_workbench_requires_the_current_signed_review_and_live_policy` |
| `pinned-downtime-upper-bound-infeasible` | Same harness | Same HTTP test (`policy_changed_*` holds when live policy no longer matches capture) |
| `mandatory-joint-gap-insufficient-evidence` | Same harness | Workbench `evidenceGaps` path when reviewed capture lacks joint evidence |
| `pinned-freeze-prefers-staged-rollout` | Same harness | HTTP `current` scenario staged alternative (`staged` rollout id, `authorizesExecution` false) |
| `compensating-selects-required-mitigator` | Same harness (ABC fixture) | Signed reviewed portfolio reports (`SignedReviewedPortfolioReportTests`) |

**Agent verification (scoped):**

```bash
export PATH="$HOME/.dotnet:$PATH"
dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj -c Release \
  --filter 'FullyQualifiedName~Fnd121UncertaintyOracleHarnessTests'
dotnet test ArchLucid.Api.Tests/ArchLucid.Api.Tests.csproj -c Release \
  --filter 'FullyQualifiedName~RemediationPortfolioWorkbenchHttpTests.Mounted_workbench_requires_the_current_signed_review_and_live_policy'
```

Mounted HTTP uses in-memory test host + signed spool (not `pr-focused-api-sql`). Oracle cases do **not** substitute for running the HTTP test when claiming mounted FND-121 pairing.