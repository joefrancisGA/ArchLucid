# FND-143 — causal-layer remediation advisory (engineering slice 1)

**Status:** In progress (2026-12-08). **Backlog:** `ACTIVE_TECHNICAL_BACKLOG.md` **FND-143**.

## Delivered in slice 1

- Contracts: `SystemicRootCauseRemediationAdvisoryResponse`, `SystemicRootCauseRemediationLayerOption`, `SystemicBenefitDedupSummary`, `RemediationCausalLayerKind`.
- `SystemicRootCauseBenefitDedupCalculator` — unions findings/paths/cut points so shared-module benefit is not double-counted against per-resource fixes.
- `SystemicRootCauseRemediationAdvisoryService` + read API `GET …/reviews/{runId}/systemic-root-cause-remediation-advisory`.
- Portfolio optimizer tie-break: `VerifiedSharedModulePreference` on objective ties in `RemediationPortfolioOptionComparison`.
- Regressions: `SystemicRootCauseRemediationAdvisoryServiceTests`.

## Explicitly not claimed

- Full reviewed workbench capture binding, staged rollout execution, or Terraform/workbench mutation.
- Durable verification milestones (**FND-144**) or independent assurance worlds (**FND-145**).

## Next slices (ordered)

1. Bind advisory layer options to reviewed `RemediationPortfolioProposal` actions/causes with evidence references.
2. Pareto frontier integration with operational prerequisite receipts and human approval gates.