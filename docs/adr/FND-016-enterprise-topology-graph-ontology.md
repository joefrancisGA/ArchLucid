> **Scope:** December 2026 enterprise topology graph ontology draft for contributors. Acceptance lives in ADR 0122; this file does not add ingestion adapters or a graph store.

# ADR FND-016 — Enterprise topology graph ontology exchange

**Superseded for acceptance status by** [ADR 0122](../architecture/adrs/0122-fnd-016-enterprise-topology-graph-ontology.md) (**Accepted** 2026-12-10). This file retains the contributor draft.

Status: Proposed draft; see ADR 0122. No production graph ingestion or reconciliation is implemented here.

## Source mapping

- [`docs/architecture/FND117_OPERATIONAL_DEPENDENCY_GRAPH.md`](../architecture/FND117_OPERATIONAL_DEPENDENCY_GRAPH.md): operational node kinds and `depends_on` direction (dependent → dependency).
- [`schemas/architecture/read-only-snapshot/1.0.0.schema.json`](../../schemas/architecture/read-only-snapshot/1.0.0.schema.json) (FND-011): exchange envelope with freshness, lineage, and `readOnly=true`.
- Golden corpus and analyzer graphs: `TrustBoundary`, `DEPENDS_ON`, `CONNECTS_TO`, and related security engines already consume topology shapes in persisted snapshots.

## Decision

Define a versioned **ontology-conformant topology graph exchange** (`architecture.topology-graph-ontology` v1.0.0) with:

- Canonical **node kinds** for applications, business services, infrastructure, networks, identities, DNS, data stores, external integrations, generic assets, and trust boundaries.
- Canonical **edge kinds** for dependencies, identity use, trust, data flow, connectivity, and hosting relationships.
- Per-node and per-edge **evidence provenance** (`declared`, `observed`, `inferred`) with freshness and evidence references. Observed and declared claims require at least one evidence reference. Inferred claims must keep `freshnessStatus=unknown`.
- Optional **operational** annotations aligned with FND-117 (business criticality, requirement, failover metadata) without upgrading provenance.

`readOnly=true` is a contract constraint, not authorization. A valid document does not prove reachability, trust enforcement, or remediation safety.

## Required implementation gates

1. Do not create a second graph store, collector, or ingestion adapter in the schema-only slice.
2. Derive tenant/workspace/project scope from server-side authentication in any future adapter; do not trust unauthenticated body identifiers.
3. Preserve `unknown` freshness at document and provenance layers until independently evaluated.
4. Missing edges remain “not observed,” not proof of absence.
5. FND-017 ingestion adapters, FND-018 reconciliation, and FND-020 attack-path engines must map native graph shapes onto this vocabulary rather than invent parallel type strings.

## Integration plan

After independent review, add optional adapters that project FND-011 snapshots and FND-117 operational graphs into this exchange shape for cross-product readers. Contract tests cover write rejection, enum enforcement, and provenance rules. This change does not modify 1.0 runtime behavior.