> **Scope:** ADR 0148 — FND-043 cost-aware adaptive analysis exchange (schema only).

# ADR 0148: FND-043 cost-aware adaptive analysis

- **Status:** Accepted
- **Date:** 2026-12-11

## Context

Decision explanations (FND-042) may require citation acknowledgment before relying on automated depth. The active backlog row **FND-043** asks for **cost-aware adaptive analysis**: compute budgets, information gain, staged depth, and stop rules.

This ADR closes **FND-043** at a read-only **analysis control document** linked to FND-042 explanation verdicts—without scheduling or metering live compute.

## Decision

Accept **`schemas/architecture/cost-aware-adaptive-analysis/1.0.0.schema.json`**, catalog record `architecture.cost-aware-adaptive-analysis`, and reference assembly in `scripts/integration/fnd043_cost_aware_adaptive_analysis.py`.

**Control rules (v1.0.0):**

- `analysisStages` declare depth, estimated token cost, and minimum information gain.
- `stopRules` halt or throttle on budget exhaustion, low gain, or active citation gates.
- `staged_throttle` when explanation verdict is `citations_required` (fewer stages in offline fixture).
- `budgetAwarePlanningOnly: true` on every document.

**Explicit non-decisions:** no runtime autoscaler, no billing integration, and no bypass of tenant cost guardrails where they exist in product code.

## Consequences

- **Positive:** FND-043 engineering row closes at planning-schema scope; what-if simulation rows can reference stable analysis control verdicts.
- **Follow-up:** Executable depth control remains platform work outside this exchange.