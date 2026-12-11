> **Scope:** ADR 0143 — FND-038 false-positive / false-negative evaluation exchange (schema only).

# ADR 0143: FND-038 false-positive and false-negative evaluation

- **Status:** Accepted
- **Date:** 2026-12-11

## Context

Risk reduction impact estimation (FND-037) may remain `bounded_only` when upstream measurements are censored. The active backlog row **FND-038** asks for **false-positive and false-negative evaluation**, including calibration, reviewer adjudication, coverage gaps, drift, and an **advisory conformal routing pilot** scope note.

This ADR closes **FND-038** at a read-only **evaluation document** reporting adjudicated FP/FN counts, conformal prediction-set statistics, and coverage findings—without enabling automated review routing or remediation authority.

## Decision

Accept **`schemas/architecture/false-positive-negative-evaluation/1.0.0.schema.json`**, catalog record `architecture.false-positive-negative-evaluation`, and reference assembly in `scripts/integration/fnd038_false_positive_negative_evaluation.py`.

**Evaluation rules (v1.0.0):**

- `calibrationMetrics` include adjudicated confusion counts and optional FP/FN rates.
- `conformalRoutingPilot` reports singleton, multi, and empty prediction-set counts at a target coverage.
- `under_sampled` when adjudicated sample size is below the reference minimum (30) or upstream impact is bounded.
- `advisoryOnly: true` on every document.

**Explicit non-decisions:** no production conformal model training, no merge-blocking calibration gates, and no automatic route selection.

## Consequences

- **Positive:** FND-038 engineering row closes at evaluation-reporting schema scope; model governance rows can reference stable verdict enums.
- **Follow-up:** Owner-authorized labeled cohorts and live routing pilots remain outside this exchange (see backlog conformal pilot acceptance criteria).