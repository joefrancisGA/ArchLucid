> **Scope:** ADR 0140 — FND-035 adversarial evaluation harness exchange (schema only).

# ADR 0140: FND-035 adversarial evaluation harness

- **Status:** Accepted
- **Date:** 2026-12-11

## Context

Verification harness reporting (FND-034) gates security corrections before adversarial learning. The active backlog row **FND-035** asks for an **adversarial evaluation harness**: authorized simulated attack-vs-defense experiments and reproducible cohorts.

This ADR closes **FND-035** at a read-only **evaluation document** with authorization envelope, cohort seeds, experiment runs, and verdict linked to FND-034 release gates—without running live attacks or mutating production tenants.

## Decision

Accept **`schemas/architecture/adversarial-evaluation-harness/1.0.0.schema.json`**, catalog record `architecture.adversarial-evaluation-harness`, and reference assembly in `scripts/integration/fnd035_adversarial_evaluation_harness.py`.

**Harness rules (v1.0.0):**

- `authorizationEnvelope` records owner-authorized simulation scope and validity window.
- `experimentCohorts` carry `reproducibilitySeed` for cohort replay.
- `experimentRuns` record attack/defense scenario pairs with `outcome`.
- Runs are `blocked` when FND-034 `releaseGateVerdict` is `blocked`.
- `authorizedSimulationOnly: true` on every document.

**Explicit non-decisions:** no unauthorized red-team execution, no customer production targeting, and no automatic control mutation from experiment outcomes.

## Consequences

- **Positive:** FND-035 engineering row closes at adversarial evaluation schema scope; downstream measurement rows can reference stable run outcomes.
- **Follow-up:** Live authorized adversarial ranges remain owner-authorized organizational programs outside this exchange.