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

## Delivered in slice 2

- `SystemicRootCausePortfolioProposalBinder` — draft cause/action rows with evidence refs (findings, paths, cut points, systemic candidates).
- `portfolioProposalBinding` on remediation advisory response; operational finding resolution via natural key `architecture.run.finding`.
- Regressions: `SystemicRootCausePortfolioProposalBinderTests`.

## Delivered in slice 3

- `POST …/systemic-root-cause-remediation-advisory/portfolio-compare` — prerequisite receipt + reviewed graph binding compare with `VerifiedSharedModulePreference` from confirmed shared-module advisory recommendation.
- `SystemicRootCauseRemediationPortfolioCompareService`.

## Delivered in slice 4

- `SystemicRootCausePortfolioActionIdResolver` — stable portfolio graph action ids from active pattern matches.
- `resolvedPortfolioActionIds` on action drafts; `suggestedPortfolioCompareBindings` on advisory response.

## Delivered in slice 5

- `SystemicRemediationReviewedCaptureAttachment` + digest on advisory / `portfolioProposalBinding` for custodian merge into signed reviewed capture.

## Delivered in slice 6

- `POST …/systemic-remediation-reviewed-capture-attachment/validate` and portfolio-compare attachment gate (`SystemicRemediationReviewedCaptureAttachmentValidator`).

## Delivered in slice 7

- Read validated `.systemic-remediation-capture.json` spool sidecar (`SignedSystemicRemediationReviewedCaptureSource`); advisory sets `reviewedCaptureAttachmentFromSpool`.

## Delivered in slice 8

- Custodian runbook: [SYSTEMIC_CAPTURE_SPOOL_PUBLISH.md](../engineering/SYSTEMIC_CAPTURE_SPOOL_PUBLISH.md).

## Delivered in slice 9

- `portfolio-compare` accepts `ConcentrationGraphPreviewOptions` (shared `ConcentrationGraphPreviewBindingResolver` with FND-150 receipts).

## Next slices (ordered)

1. Automation to mint spool envelope from validated attachment (still administrator-signed).