> **Scope:** ADR 0155 — FND-050 observability and SLO framework exchange (schema only).

# ADR 0155: FND-050 observability and SLO framework

- **Status:** Accepted
- **Date:** 2026-12-11

## Context

Event bus and workflow durability planning (FND-049) may report **durability_gap** before outbox and retry policies are plan-ready. The active backlog row **FND-050** asks for an **observability and SLO framework**: latency, remediation throughput, errors, queue depth, and safety incidents.

This ADR closes **FND-050** at a read-only **SLO target document** linked to FND-049 durability verdicts—without provisioning dashboards, paging, or live SLO burn-rate automation.

## Decision

Accept **`schemas/architecture/observability-slo-framework/1.0.0.schema.json`**, catalog record `architecture.observability-slo-framework`, and reference assembly in `scripts/integration/fnd050_observability_slo_framework.py`.

**Observability rules (v1.0.0):**

- `sloTargets` declare latency, throughput, error, queue-depth, and safety-incident objectives.
- `observability_gap` when durability is `durability_gap`.
- `slo_framework_ready` when durability is `durability_plan_ready`.
- `observabilitySloFrameworkPlanningOnly: true` on every document.

**Explicit non-decisions:** no Application Insights workspace creation, no on-call paging policies, and no automated error-budget enforcement.

## Consequences

- **Positive:** FND-050 engineering row closes at SLO-framework schema scope; disaster-recovery and kill-switch rows can reference stable observability verdict enums.
- **Follow-up:** Live telemetry pipelines and burn-rate alerting remain platform work outside this exchange.