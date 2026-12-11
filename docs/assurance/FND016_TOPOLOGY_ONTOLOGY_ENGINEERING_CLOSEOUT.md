> **Scope:** Engineering closeout for the FND-016 enterprise topology graph ontology schema. This document does not add ingestion, reconciliation, or attack-path execution.

# FND-016 topology ontology engineering closeout

**Closed:** 2026-12-10  
**Scope:** Enterprise topology graph ontology JSON Schema, catalog entry, and contract tests only.

## Delivered

- [ADR 0122](../architecture/adrs/0122-fnd-016-enterprise-topology-graph-ontology.md) (**Accepted**).
- Contributor draft [`docs/adr/FND-016-enterprise-topology-graph-ontology.md`](../adr/FND-016-enterprise-topology-graph-ontology.md).
- `schemas/architecture/topology-graph-ontology/1.0.0.schema.json` and updated [`schemas/architecture/catalog.json`](../../schemas/architecture/catalog.json) record `architecture.topology-graph-ontology`.
- `scripts/tests/test_fnd016_topology_graph_ontology.py`, `scripts/tests/test_fnd016_topology_graph_ontology_engineering_closeout_smoke.py`, and `.github/workflows/fnd016-topology-graph-ontology.yml` (`workflow_dispatch` only).

## Not claimed

- Architecture graph ingestion adapters (FND-017) or cloud collectors.
- Temporal graph history (FND-019). FND-018 reconciliation closes separately ([FND018 closeout](FND018_TOPOLOGY_RECONCILIATION_ENGINEERING_CLOSEOUT.md)).
- Attack-path reachability engines (FND-020) or remediation execution.
- Retrofitting all persisted `nodeType` / `edgeType` strings to the canonical enums at write time.
- Any change to remediation-safety reference modules (`scripts/integration/fnd016_recovery_stop_gate.py`, and related files).

## Follow-up

- **Delivered (reference):** `scripts/integration/fnd011_topology_ontology_projection.py` projects a validated FND-011 read-only envelope into this exchange shape; `scripts/tests/test_fnd011_topology_ontology_projection.py` validates against the ontology schema. Not wired to HTTP or persistence.
- **GTM / owner:** FND-117 operational dependency graph → ontology reference projection (**G-OPS-32**). Production writers, enum retrofit at persist time, and buyer-facing export (**G-OPS-33**).