> **Scope:** ADR 0142 — FND-037 risk reduction impact estimator exchange (schema only).

# ADR 0142: FND-037 risk reduction impact estimator

- **Status:** Accepted
- **Date:** 2026-12-11

## Context

Defensive advantage measurement (FND-036) may remain censored when upstream adversarial and verification gates block execution. The active backlog row **FND-037** asks for a **risk reduction impact estimator**: people protected with causal evidence and uncertainty bounds.

This ADR closes **FND-037** at a read-only **estimator document** with population segment estimates linked to FND-036 verdicts—without HRIS integration, causal inference services, or buyer-facing claims beyond documented evidence grades.

## Decision

Accept **`schemas/architecture/risk-reduction-impact-estimator/1.0.0.schema.json`**, catalog record `architecture.risk-reduction-impact-estimator`, and reference derivation in `scripts/integration/fnd037_risk_reduction_impact_estimator.py`.

**Estimator rules (v1.0.0):**

- `impactEstimates` report at-risk population, point estimate, and uncertainty bounds per segment.
- `causalEvidenceGrade` is `observed`, `inferred`, or `insufficient`.
- `bounded_only` when measurements are censored but upper uncertainty bounds remain meaningful.
- `advisoryEstimateOnly: true` on every document.

**Explicit non-decisions:** no population census ingestion, no automated causal identification, and no GTM-ready impact marketing figures from schema data alone.

## Consequences

- **Positive:** FND-037 engineering row closes at impact-estimation schema scope; evaluation rows can reference stable verdict enums.
- **Follow-up:** Owner-authorized population and outcome studies remain outside this exchange.