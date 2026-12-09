# FND-142 — systemic root-cause identification (engineering slice 1)

**Status:** In progress (2026-12-08). **Backlog:** `ACTIVE_TECHNICAL_BACKLOG.md` **FND-142**.

## Delivered in slice 1

- Contracts: `SystemicRootCauseCandidate`, `SystemicRootCauseCandidateResponse`, `SystemicRootCauseAttributionStatus`.
- Deterministic analyzer `DeploymentProvenanceSystemicRootCauseAnalyzer` — shared Terraform module instances with two or more `deployedBy` resources become **candidate** causes only (never auto-confirmed).
- Read API: `GET /v1/architecture/reviews/{runId}/systemic-root-cause-candidates` via `SystemicRootCauseCandidateQueryService` (composes FND-141 deployment provenance).
- Regressions: `DeploymentProvenanceSystemicRootCauseAnalyzerTests`.

## Explicitly not claimed

- Causal verification, counterfactuals, cut-point or finding correlation (**FND-142** remainder).
- Remediation optimizer integration (**FND-143**), durable verification milestones (**FND-144**), independent assurance worlds (**FND-145**).
- Confirmed / refuted / inconclusive promotion without separate verification pipeline.

## Next slices (ordered)

1. Correlate candidates with normalized findings and attack-path commonality.
2. Property-level causal verification and refutation markers.
3. Portfolio optimizer (`FND-088` / **FND-143**) consumption with deduplicated benefit.