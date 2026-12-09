# FND-142 — systemic root-cause identification (engineering slices 1–3)

**Status:** Engineering **closed** (2026-12-09). **Backlog:** row removed; see [FND142–FND145 closeout](FND142_145_ENGINEERING_CLOSEOUT.md).

## Delivered in slice 1

- Contracts: `SystemicRootCauseCandidate`, `SystemicRootCauseCandidateResponse`, `SystemicRootCauseAttributionStatus`.
- Deterministic analyzer `DeploymentProvenanceSystemicRootCauseAnalyzer` — shared Terraform module instances with two or more `deployedBy` resources become **candidate** causes only (never auto-confirmed).
- Read API: `GET /v1/architecture/reviews/{runId}/systemic-root-cause-candidates` via `SystemicRootCauseCandidateQueryService` (composes FND-141 deployment provenance).
- Regressions: `DeploymentProvenanceSystemicRootCauseAnalyzerTests`.

## Delivered in slice 2

- `SystemicRootCauseFindingCorrelator` links candidates to architecture findings (graph node / ARM overlap) and inventory attack paths (hop `CloudResourceId` overlap) when an advisory inventory snapshot id is pinned.
- `CorrelatedFindingIds`, `CorrelatedAttackPathIds`, and explicit gaps (`finding_correlation_absent`, `attack_path_commonality_absent`) on each candidate.
- `SystemicRootCauseCandidateQueryService` loads run findings/graph snapshots and inventory path context for correlation at read time.
- Regressions: `SystemicRootCauseFindingCorrelatorTests`.

## Delivered in slice 3

- `SystemicRootCauseCausalVerifier` with property-level markers (`deployment.moduleAddressUniformity`, `deployment.runtimeObservationCoverage`, `symptom.resourceAlignment`, `configuration.moduleVersionPresent`).
- `CorrelatedCutPointIds` via collapsed attack-path overlap; gap `cut_point_commonality_absent`.
- Conservative attribution rollup to `confirmed`, `refuted`, or `inconclusive` (never from correlation alone).
- Regressions: `SystemicRootCauseCausalVerifierTests`.

## Delivered in slice 4

- Bounded counterfactual marker `counterfactual.sharedCauseUniqueness` and promotion flags `CutPointPromotionEligible` / `HumanReviewOverrideRecommended`.
- Regressions: `SystemicRootCauseCloseoutSliceTests`.

## Out of scope (long-form)

- FND-147 persisted human adjudication and cut-point promotion execution.