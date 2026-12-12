> **Scope:** ADR 0151 — FND-046 architecture alternatives optimizer exchange (schema only).

# ADR 0151: FND-046 architecture alternatives optimizer

- **Status:** Accepted
- **Date:** 2026-12-11

## Context

Resilience and contingency analysis (FND-045) may report **continuity_gap** while counterfactual review remains scoped. The active backlog row **FND-046** asks for an **architecture alternatives optimizer**: Pareto tradeoffs across risk, cost, performance, and compliance.

This ADR closes **FND-046** at a read-only **alternatives document** linked to FND-045 resilience verdicts—without selecting, approving, or deploying any target architecture.

## Decision

Accept **`schemas/architecture/architecture-alternatives-optimizer/1.0.0.schema.json`**, catalog record `architecture.architecture-alternatives-optimizer`, and reference assembly in `scripts/integration/fnd046_architecture_alternatives_optimizer.py`.

**Optimizer rules (v1.0.0):**

- `architectureAlternatives` declare four normalized objective scores (lower is better).
- `paretoFrontierAlternativeIds` lists non-dominated alternatives.
- `frontier_incomplete` when resilience is `continuity_gap` or the frontier is too thin.
- `frontier_ready` when resilience is `continuity_sufficient` and at least two alternatives sit on the frontier.
- `paretoTradeoffPlanningOnly: true` on every document.

**Explicit non-decisions:** no auto-selection, no deployment pipelines, and no substitution for human architecture review.

## Consequences

- **Positive:** FND-046 engineering row closes at Pareto-planning schema scope; multi-tenant isolation verification rows can reference stable optimizer verdict enums.
- **Follow-up:** Interactive tradeoff visualization remains product work outside this exchange.