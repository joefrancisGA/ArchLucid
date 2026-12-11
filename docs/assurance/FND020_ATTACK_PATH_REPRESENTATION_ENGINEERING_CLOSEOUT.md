> **Scope:** FND-020 attack path representation at exchange-schema scope only.

# FND-020 attack path representation engineering closeout

**Closed:** 2026-12-11  
**Scope:** Attack path exchange schema, catalog entry, reference hop validation and optional bounded BFS.

## Delivered

- [ADR 0125](../architecture/adrs/0125-fnd-020-attack-path-representation.md) (**Accepted**).
- `schemas/architecture/attack-path-representation/1.0.0.schema.json` and catalog record `architecture.attack-path-representation`.
- `scripts/integration/fnd020_attack_path_representation.py` and `scripts/tests/test_fnd020_attack_path_representation.py`.
- `.github/workflows/fnd020-attack-path-representation.yml` (`workflow_dispatch`).

## Not claimed

- Production reachability engines, attacker-state APIs (FND-151–FND-156), or authorization decisions.
- Live path simulation against tenant inventory without owner-authorized cohort (**G-OPS-31** / **M-321**).

## Follow-up

Control and policy knowledge graph closes at FND-021 ([FND021 closeout](FND021_CONTROL_POLICY_KNOWLEDGE_GRAPH_ENGINEERING_CLOSEOUT.md)).