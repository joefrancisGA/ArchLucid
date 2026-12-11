> **Scope:** FND-021 control and policy knowledge graph at exchange-schema scope only.

# FND-021 control and policy knowledge graph engineering closeout

**Closed:** 2026-12-11  
**Scope:** Knowledge graph exchange schema, catalog entry, reference document builder and topology enrichment.

## Delivered

- [ADR 0126](../architecture/adrs/0126-fnd-021-control-policy-knowledge-graph.md) (**Accepted**).
- `schemas/architecture/control-policy-knowledge-graph/1.0.0.schema.json` and catalog record `architecture.control-policy-knowledge-graph`.
- `scripts/integration/fnd021_control_policy_knowledge_graph.py` and `scripts/tests/test_fnd021_control_policy_knowledge_graph.py`.
- `.github/workflows/fnd021-control-policy-knowledge-graph.yml` (`workflow_dispatch`).

## Not claimed

- Policy pack persistence, effective governance merge (ADR 0007), or compliance scoring APIs.
- Live control verification against tenant inventory without owner-authorized cohort (**G-OPS-31** / **M-321**).

## Follow-up

Data sensitivity and blast-radius modeling closes at FND-022 ([FND022 closeout](FND022_DATA_SENSITIVITY_BLAST_RADIUS_ENGINEERING_CLOSEOUT.md)).