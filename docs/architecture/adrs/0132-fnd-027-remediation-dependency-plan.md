> **Scope:** ADR 0132 — FND-027 remediation dependency plan exchange (schema only).

# ADR 0132: FND-027 remediation planner and dependency DAG

- **Status:** Accepted
- **Date:** 2026-12-11

## Context

FND-007 defines remediation **proposal** exchange at schema scope. The active backlog row **FND-027** asks for a remediation planner that orders proposed fixes with prerequisites, conflicts, and constraints.

This ADR closes **FND-027** at a read-only **dependency plan** exchange that names steps, DAG edges, mutex conflicts, and planning constraints without executing changes or replacing FND-007 proposal semantics.

## Decision

Accept **`schemas/architecture/remediation-dependency-plan/1.0.0.schema.json`**, catalog record `architecture.remediation-dependency-plan`, and reference planners in `scripts/integration/fnd027_remediation_dependency_plan.py`.

**Plan rules (v1.0.0):**

- `remediationSteps` declare `actionKind`, `targetRef`, and `priority`.
- `dependencies` support `prerequisite`, `ordering`, and `mutex` kinds.
- Reference summarization computes prerequisite-respecting `orderedStepIds` and an effort-weighted `criticalPathStepIds`.
- `mutex` edges generate `conflicts` with resolution hints.
- Optional `constraints` name approval, maintenance-window, or blast-radius limits.
- Documents are `readOnly=true` planning artifacts.

**Explicit non-decisions:** no autonomous remediation execution (FND-029+), no production change application, no override of FND-014 safe dry-run enforcement.

## Consequences

- **Positive:** FND-027 engineering row closes at planner DAG schema scope; FND-028 template packs can reference ordered step IDs.
- **Follow-up:** Sandboxed executor and controller state machine remain later FND rows.