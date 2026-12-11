> **Scope:** ADR 0125 — FND-020 attack path representation exchange (schema + reference validation only).

# ADR 0125: FND-020 attack-path representation

- **Status:** Accepted
- **Date:** 2026-12-11

## Context

FND-016 defines ontology-shaped topology documents with authorized edge kinds (`depends_on`, `uses_identity`, `trust`, `data_flow`, `connectivity`, `hosts`). FND-018 and FND-019 add reconciliation and temporal diff reports. The active backlog row **FND-020** asks for authorized reachability and control-path modeling with confidence before control and policy knowledge graphs (FND-021).

Production attacker-state APIs (FND-151–FND-156) and hardened path engines remain separate shipped or proposed tracks. This ADR closes **FND-020** at a read-only exchange document for **explicit hop chains** validated against an FND-016 graph, plus an optional bounded breadth-first reference search for fixtures and offline regression.

## Decision

Accept **`schemas/architecture/attack-path-representation/1.0.0.schema.json`**, catalog record `architecture.attack-path-representation`, and reference helpers in `scripts/integration/fnd020_attack_path_representation.py`:

- `build_attack_path_representation_from_hops` validates contiguous hops against ontology edges and rolls up per-hop confidence.
- `find_reference_attack_path_representation` performs bounded BFS using default traversal kinds: `trust`, `connectivity`, `depends_on`, `uses_identity`, `data_flow`, `hosts`.

**Report rules (v1.0.0):**

- Documents pin `entryNodeId`, `targetNodeId`, `graphDocumentId`, and `evaluatedAt`.
- `pathFeasibility`: `feasible`, `infeasible`, or `uncertain` (reference builder emits `feasible` or `infeasible` only).
- Hop `confidence` and `overallConfidence`: `high`, `medium`, `low`, `unknown` (defaults derived from edge provenance when omitted).
- Reports are `readOnly=true` exchange documents, not authorization decisions or live attack simulation.

**Explicit non-decisions:** no production reachability service, no FND-151 attacker-state HTTP, no policy PDP integration, no mutation of topology graphs.

## Consequences

- **Positive:** FND-020 engineering row closes at schema and reference-validation scope; FND-021 can compose on stable hop semantics.
- **Follow-up:** Production path engines and buyer-facing attack-path claims remain product and assurance owner decisions.