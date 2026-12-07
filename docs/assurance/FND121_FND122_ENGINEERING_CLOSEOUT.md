# FND-121 / FND-122 — agent engineering closeout (2026-12-07)

## Verified agent-owned scope

| ID | Evidence |
| --- | --- |
| **FND-121** | `BoundedRemediationPortfolioOptimizer.OptimizeUnderUncertainty`, `RemediationPortfolioWorkbenchAdvisory`, signed reviewed-portfolio spool reader, factory summary workbench mount; `RemediationPortfolioUncertaintyTests`; four cases in [`tests/assurance/fnd121/uncertainty-oracle-cases.json`](../../tests/assurance/fnd121/uncertainty-oracle-cases.json) via `Fnd121UncertaintyOracleHarnessTests` |
| **FND-122** | Operational plan preflight/review, `OperationalPlanTimingRollbackHonesty`, fnd122 negative controls, `SignedRemediationTimingAdvisoryReader`, instance query mount (`RemediationInstanceTimingAdvisoryMountTests`), [pr-operational-plan-review.yml](../../.github/workflows/pr-operational-plan-review.yml) |

Details: [FND121_FND122_OFFLINE_ASSURANCE.md](FND121_FND122_OFFLINE_ASSURANCE.md). All paths keep `authorizesExecution: false` / advisory-only semantics.

## Not closed by this record (owner / staging)

| Remainder | GTM |
| --- | --- |
| Hosted workbench acceptance with signed reviewed captures; representative portfolio optimizer claims beyond pinned fixtures | **G-ASSURANCE-22** (reuse **G-ASSURANCE-09** / **G-ASSURANCE-10** when scope matches) |
| Custodian-signed rollback rehearsal on authorized instances; execution approval and live timing gates beyond read-only advisory | **G-ASSURANCE-23** |

Reopen engineering only on a confirmed authorization bypass, a missing enforcement regression, or explicit owner authorization for new product scope.

## Commands (local)

See [FND121_FND122_OFFLINE_ASSURANCE.md#local-verification](FND121_FND122_OFFLINE_ASSURANCE.md#local-verification).