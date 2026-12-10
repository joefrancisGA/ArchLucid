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

## Delivered in slice 2 (portfolio proposal binding)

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

## Delivered in slice 10

- `scripts/assurance/mint_systemic_remediation_reviewed_capture_spool.py` — custodian ECDSA P-256 mint for `{project}.systemic-remediation-capture.json` (`OperationalRouteEvidenceEnvelope`).
- Runbook: [SYSTEMIC_CAPTURE_SPOOL_PUBLISH.md](../engineering/SYSTEMIC_CAPTURE_SPOOL_PUBLISH.md#mint-automation-fnd-143-slice-10).

## Delivered in slice 11

- CI round-trip: `SystemicRemediationCapturePythonMintRoundTripTests` invokes the mint script and asserts `SignedSystemicRemediationReviewedCaptureSource` reads the attachment; wired via `scripts/ci/tests/test_fnd143_mint_csharp_round_trip.py` on the FND-145 systemic remediation workflow.

## Next slices (ordered)

1. (none listed in this doc).

## Out of scope (long-form)

- Automatic proposal discovery without reviewed workbench attestation.
- Staged rollout execution or Terraform mutation.
