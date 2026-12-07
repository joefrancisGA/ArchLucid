# FND-124 — Azure transport adoption gate

Engineering **does not** implement Event Grid or Event Hubs ingestion adapters while the authorized inventory capture path, SQL delivery checkpoint, and periodic admission reconciliation meet freshness and completeness requirements.

## Revisit criteria

Authorize a new transport boundary only when product or operations record **all** of:

1. Measured gap — latency, retention, throughput, or completeness the mounted capture + SQL reconciliation path cannot meet within agreed SLOs.
2. Scoped tenant/project pilot need — not a default-on product switch.
3. Owner sign-off — linked GTM or assurance row naming the evidence bundle.

Until then, events remain **triggers to schedule authorized capture**, not proof of effective state. Selective reassessment semantics stay under **FND-125** and **FND-086**.

## Existing sufficient path

See [FND124 infrastructure change ingestion and reconciliation](FND124_INVENTORY_CHANGE_RECONCILIATION.md) § Provider decision and verification.

## Implementation note

No `IInventoryChangeTransport` stub is registered in production composition. Adding one without satisfying this gate would violate the design authority decision.