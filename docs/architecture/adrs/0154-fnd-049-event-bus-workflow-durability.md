> **Scope:** ADR 0154 — FND-049 event bus and workflow durability exchange (schema only).

# ADR 0154: FND-049 event bus and workflow durability

- **Status:** Accepted
- **Date:** 2026-12-11

## Context

Secure secrets and connector credential governance (FND-048) may report **governance_gap** before scoped tokens are approved. The active backlog row **FND-049** asks for **event bus and workflow durability**: outbox, retries, idempotency, ordering, and dead-letter handling.

This ADR closes **FND-049** at a read-only **durability plan document** linked to FND-048 governance verdicts—without provisioning brokers, consumers, or live dead-letter queues.

## Decision

Accept **`schemas/architecture/event-bus-workflow-durability/1.0.0.schema.json`**, catalog record `architecture.event-bus-workflow-durability`, and reference assembly in `scripts/integration/fnd049_event_bus_workflow_durability.py`.

**Durability rules (v1.0.0):**

- `durabilityPolicies` declare outbox, retry, ordering, and dead-letter patterns.
- `messagingGuarantees` bind workflow kinds to ordering scopes.
- `durability_gap` when secrets governance is `governance_gap`.
- `durability_plan_ready` when secrets governance is `governance_ready`.
- `workflowDurabilityPlanningOnly: true` on every document.

**Explicit non-decisions:** no Service Bus topic creation, no consumer deployment, and no live poison-message handling.

## Consequences

- **Positive:** FND-049 engineering row closes at durability-plan schema scope; observability framework rows can reference stable durability verdict enums.
- **Follow-up:** Broker provisioning and exactly-once semantics validation remain platform work outside this exchange.