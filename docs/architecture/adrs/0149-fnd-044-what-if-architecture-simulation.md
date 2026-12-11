> **Scope:** ADR 0149 — FND-044 what-if architecture simulation exchange (schema only).

# ADR 0149: FND-044 what-if architecture simulation

- **Status:** Accepted
- **Date:** 2026-12-11

## Context

Cost-aware adaptive analysis (FND-043) may throttle depth before expanding counterfactual review. The active backlog row **FND-044** asks for **what-if architecture simulation**: proposed-state graph changes, counterfactual impact, and no production writes.

This ADR closes **FND-044** at a read-only **simulation document** linked to FND-043 control verdicts—without mutating declared or live topology graphs.

## Decision

Accept **`schemas/architecture/what-if-architecture-simulation/1.0.0.schema.json`**, catalog record `architecture.what-if-architecture-simulation`, and reference assembly in `scripts/integration/fnd044_what_if_architecture_simulation.py`.

**Simulation rules (v1.0.0):**

- Every `proposedGraphMutation` sets `dryRun: true`.
- `counterfactualImpacts` estimate blast radius on affected node ids.
- `scoped_preview` when analysis control is `staged_throttle` or `stop_early_budget`.
- `counterfactualOnly: true` on every document.

**Explicit non-decisions:** no Terraform apply, no ARM deployment, and no persistence of simulated graphs as declared state.

## Consequences

- **Positive:** FND-044 engineering row closes at counterfactual-package schema scope; resilience analysis rows can reference stable simulation verdict enums.
- **Follow-up:** Interactive what-if UI remains product work outside this exchange.