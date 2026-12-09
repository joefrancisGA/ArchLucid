# FND-142 — systemic root-cause identification (engineering slices 1–2)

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

## Explicitly not claimed

- Causal verification, counterfactuals, cut-point promotion, or confirmed/refuted attribution (**FND-142** remainder).
- Remediation optimizer integration (**FND-143**), durable verification milestones (**FND-144**), independent assurance worlds (**FND-145**).
- Confirmed / refuted / inconclusive promotion without separate verification pipeline.

## Next slices (ordered)

1. Property-level causal verification, refutation, and cut-point commonality.
2. Portfolio optimizer (`FND-088` / **FND-143**) consumption with deduplicated benefit.