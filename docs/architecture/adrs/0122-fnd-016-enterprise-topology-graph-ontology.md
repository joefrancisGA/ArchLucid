> **Scope:** ADR 0122 — FND-016 enterprise topology graph ontology exchange (schema only).

> **Spine doc:** [`START_HERE.md`](../../START_HERE.md).

# ADR 0122: FND-016 enterprise topology graph ontology

- **Status:** Accepted
- **Date:** 2026-12-10

## Context

FND-001 through FND-015 closed at exchange-schema scope on 2026-12-10. FND-011 pins a read-only snapshot envelope but allows free-form `nodeType` and `edgeType` strings. FND-117 already projects operational dependencies with explicit node kinds and evidence-bound edges, yet SecureNow inventory associations and ArchLucid authorship graphs still speak partially overlapping vocabularies. The active backlog row **FND-016** asks for a shared enterprise topology ontology (assets, identities, data, network, applications, trust edges) before ingestion adapters (FND-017), reconciliation (FND-018), temporal history (FND-019), and attack-path modeling (FND-020) can compose safely.

The November/December 2026 contributor draft ([`docs/adr/FND-016-enterprise-topology-graph-ontology.md`](../../adr/FND-016-enterprise-topology-graph-ontology.md)) and `schemas/architecture/topology-graph-ontology/1.0.0.schema.json` define that vocabulary as an exchange document. This acceptance does not add collectors, reconciliation jobs, or attack-path search.

**Naming note:** `scripts/integration/fnd016_*.py` implements a separate remediation-safety **reference** track. That code is unchanged by this ADR. FND-016 in the 2.0 foundations table means the topology ontology schema described here.

## Decision

Accept **`schemas/architecture/topology-graph-ontology/1.0.0.schema.json`**, indexed by [`schemas/architecture/catalog.json`](../../../schemas/architecture/catalog.json), validated by `scripts/tests/test_fnd016_topology_graph_ontology.py` and [`.github/workflows/fnd016-topology-graph-ontology.yml`](../../../.github/workflows/fnd016-topology-graph-ontology.yml).

**Record rules (v1.0.0):**

- Documents carry `schemaVersion` and `ontologyVersion` **1.0.0**, scoped tenant/workspace/project identifiers, `graphDocumentId`, capture time, document-level freshness, `readOnly=true`, and ontology-conformant `nodes` / `edges`.
- `nodeKind` and `edgeKind` use the canonical enums. Free-form type strings are rejected.
- Each node and edge includes `provenance` with `source`, `freshnessStatus`, and `evidenceRefs`. `declared` and `observed` sources require at least one evidence reference. `inferred` sources must keep `freshnessStatus=unknown`.
- `depends_on` edges follow FND-117 direction: **from dependent to dependency**.
- Optional `operational` annotations may record business criticality and requirement metadata. They do not strengthen provenance.
- `readOnly=true` is descriptive. It is not authorization and does not disable existing write paths elsewhere.

**Explicit non-decisions:** no Azure/AWS/GCP ingestion adapters; no declared-vs-observed reconciliation engine; no attack-path solver; no new HTTP route; no mutation of persisted graph snapshots to enforce this enum set at write time in this slice.

## Trade-offs

Accepting a single ontology schema lets later FND rows share one vocabulary without immediate ingestion work. The cost is that producers may still emit empty graphs or inferred edges with explicit uncertainty, and consumers must continue fail-closed interpretation. Waiting for FND-017 adapters before accepting the ontology would leave overlapping native type strings in production projections and invite parallel enum registries.

## Constraints

- FND-011 remains the envelope for integer-versioned planning snapshots until an authorized adapter maps them.
- FND-117 operational projections remain authoritative for read-only dependency queries already shipped.
- Tenant isolation and evidence resolution stay on existing gates; scope fields in the document are not proof of caller authority.
- Release-first rule: this slice is schema, catalog, contract tests, and documentation only.
- Remediation-safety reference modules under `fnd016_remediation_safety_controller.py` and related files are out of scope for this ADR.

## Expected impact

**System.** CI pins one cross-product topology vocabulary. Runtime graph persistence and collectors are unchanged.

**Security.** Documents cannot self-authorize writes or upgrade inferred relationships to observed fact without evidence references. Trust edges remain recorded relationships, not granted permissions.

**Operations.** Operators keep current snapshot and inventory surfaces. Ontology JSON is an exchange record for adapters and tests.

**Cost.** Path-filtered Python contract tests only; no new always-on ingestion jobs.

**Reliability.** Unknown freshness stays visible at document and provenance layers. Schema validation does not prove graph completeness.

**Teams.** FND-017 through FND-020 can target this schema instead of inventing per-feature node/edge enums.

## Consequences

- **Positive:** FND-016 engineering row closes at the ontology exchange schema scope.
- **Negative:** No production enforcement that all persisted graphs speak only these enums.
- **Follow-up:** Optional projection adapters from FND-011 snapshots and FND-117 queries; FND-017 ingestion only after authorized design review.