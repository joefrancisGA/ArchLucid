# FND-142 — systemic root-cause identification (engineering slices 1–3)

**Status:** In progress (2026-12-08). **Backlog:** `ACTIVE_TECHNICAL_BACKLOG.md` **FND-142**.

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

## Explicitly not claimed

- Bounded counterfactuals, cut-point **promotion**, or human-review overrides (**FND-142** remainder / **FND-147**).
- Remediation optimizer integration (**FND-143**), durable verification milestones (**FND-144**), independent assurance worlds (**FND-145**).
- Confirmed / refuted / inconclusive promotion without separate verification pipeline.

## Next slices (ordered)

1. Portfolio optimizer (`FND-088` / **FND-143**) consumption with deduplicated benefit.
2. Independent regression worlds (**FND-145**) for false-attribution controls.