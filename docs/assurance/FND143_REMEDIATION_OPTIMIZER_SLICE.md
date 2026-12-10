# FND-143 — causal-layer remediation advisory (engineering slice 1)

**Status:** Engineering **closed** (2026-12-09). **Backlog:** row removed; see [FND142–FND145 closeout](FND142_145_ENGINEERING_CLOSEOUT.md).

## Delivered in slice 1

- Contracts: `SystemicRootCauseRemediationAdvisoryResponse`, `SystemicRootCauseRemediationLayerOption`, `SystemicBenefitDedupSummary`, `RemediationCausalLayerKind`.
- `SystemicRootCauseBenefitDedupCalculator` — unions findings/paths/cut points so shared-module benefit is not double-counted against per-resource fixes.
- `SystemicRootCauseRemediationAdvisoryService` + read API `GET …/reviews/{runId}/systemic-root-cause-remediation-advisory`.
- Portfolio optimizer tie-break: `VerifiedSharedModulePreference` on objective ties in `RemediationPortfolioOptionComparison`.
- Regressions: `SystemicRootCauseRemediationAdvisoryServiceTests`.

## Delivered in slice 2

- `SystemicRootCauseRemediationPortfolioBinder` + `ISystemicRootCauseRemediationPortfolioBindingSource` (default null).
- Layer-option fields `LinkedPortfolioCauseKeys`, `LinkedPortfolioActionKeys`, `PortfolioEvidenceSha256`; response `ReviewedPortfolioProposalSha256`.

## Out of scope (long-form)

- Automatic proposal discovery without reviewed workbench attestation.
- Staged rollout execution or Terraform mutation.