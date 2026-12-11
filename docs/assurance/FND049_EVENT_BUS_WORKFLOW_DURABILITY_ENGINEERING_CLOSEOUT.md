> **Scope:** FND-049 event bus durability at exchange-schema scope only.

# FND-049 event bus and workflow durability engineering closeout

**Closed:** 2026-12-11  
**Scope:** Outbox/retry/DLQ policy patterns; offline fixture yields **durability_gap** under FND-048 `governance_gap`.

## Delivered

- [ADR 0154](../architecture/adrs/0154-fnd-049-event-bus-workflow-durability.md) (**Accepted**).
- `schemas/architecture/event-bus-workflow-durability/1.0.0.schema.json` and catalog record `architecture.event-bus-workflow-durability`.
- `scripts/integration/fnd049_event_bus_workflow_durability.py` and contract tests.
- `.github/workflows/fnd049-event-bus-workflow-durability.yml` (`workflow_dispatch`).

## Not claimed

- Live message buses, consumer scaling, or operational DLQ replay tooling.

## Follow-up

Data residency and privacy governance (FND-052) is the next Low foundations table row after FND-051 disaster recovery closeout.