> **Scope:** ADR 0150 — FND-045 resilience and contingency analysis exchange (schema only).

# ADR 0150: FND-045 resilience and contingency analysis

- **Status:** Accepted
- **Date:** 2026-12-11

## Context

What-if simulation (FND-044) may remain scoped with elevated counterfactual blast radius. The active backlog row **FND-045** asks for **resilience and contingency analysis**: N-1/N-2 dependencies, common-mode failures, and critical service continuity.

This ADR closes **FND-045** at a read-only **resilience document** linked to FND-044 simulation verdicts—without executing failover, DR tests, or production remediation.

## Decision

Accept **`schemas/architecture/resilience-contingency-analysis/1.0.0.schema.json`**, catalog record `architecture.resilience-contingency-analysis`, and reference assembly in `scripts/integration/fnd045_resilience_contingency_analysis.py`.

**Resilience rules (v1.0.0):**

- `dependencyFailureScenarios` model N-1, N-2, and optional common-mode failures.
- `continuityAssessments` declare tiers and RTO hours for dependent services.
- `continuity_gap` when simulation is `scoped_preview` or blast radius is at or above 0.4.
- Common-mode scenarios included only when simulation is `full_counterfactual`.
- `advisoryResilienceOnly: true` on every document.

**Explicit non-decisions:** no automated failover orchestration, no SLA attestation, and no substitution for owner-run DR exercises.

## Consequences

- **Positive:** FND-045 engineering row closes at contingency-package schema scope; alternatives optimizer rows can reference stable resilience verdict enums.
- **Follow-up:** Operational resilience testing remains owner and platform work outside this exchange.