> **Scope:** ADR 0141 — FND-036 defensive advantage measurement exchange (schema only).

# ADR 0141: FND-036 defensive advantage measurement

- **Status:** Accepted
- **Date:** 2026-12-11

## Context

Adversarial evaluation (FND-035) produces authorized experiment runs whose timing may be incomplete. The active backlog row **FND-036** asks for **defensive advantage measurement**: time to exploitation versus verified remediation with censored outcomes.

This ADR closes **FND-036** at a read-only **measurement document** with outcome observations, advantage metrics, and verdict—without live SOC telemetry or production timing collection.

## Decision

Accept **`schemas/architecture/defensive-advantage-measurement/1.0.0.schema.json`**, catalog record `architecture.defensive-advantage-measurement`, and reference derivation in `scripts/integration/fnd036_defensive_advantage_measurement.py`.

**Measurement rules (v1.0.0):**

- Observations map from FND-035 `experimentRuns` with `censorshipStatus`.
- Defensive advantage uses `timeToExploitationHours` minus `timeToRemediationHours` on observed rows.
- `censored_majority` when no fully observed outcomes remain.
- `reportingOnly: true` on every document.

**Explicit non-decisions:** no streaming telemetry pipeline, no survival-analysis engine, and no buyer-facing SLA claims from schema documents alone.

## Consequences

- **Positive:** FND-036 engineering row closes at measurement-reporting schema scope; impact estimators can reference stable verdict enums.
- **Follow-up:** Production timing ingestion remains owner-authorized platform work outside this exchange.