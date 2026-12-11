> **Scope:** ADR 0124 — FND-019 temporal topology change history exchange (schema + reference diff only).

# ADR 0124: FND-019 temporal graph and change history

- **Status:** Accepted
- **Date:** 2026-12-11

## Context

FND-016 defines ontology-shaped topology documents. FND-018 defines declared-vs-observed reconciliation outcomes. The backlog row **FND-019** asks for point-in-time topology, impact diff, lineage, and snapshot retention semantics before attack-path modeling (FND-020).

Production temporal coherence (FND-130–FND-135) and graph-at-time APIs remain separate shipped or GTM tracks. This ADR closes **FND-019** at an exchange report for **two time-ordered FND-016 graphs**.

## Decision

Accept **`schemas/architecture/topology-temporal-history/1.0.0.schema.json`**, catalog record `architecture.topology-temporal-history`, and reference builder `build_topology_temporal_history_report` in `scripts/integration/fnd019_topology_temporal_history.py` (implemented atop FND-018 reconciliation).

**Report rules (v1.0.0):**

- Inputs pin `earlierGraphDocumentId` / `laterGraphDocumentId` with capture timestamps; later capture must not precede earlier.
- Node and edge `changeKind` values: `added`, `removed`, `modified`, `unchanged`, `uncertain`.
- Summary counters accompany explicit change lists. Reports are `readOnly=true` exchange documents, not retention enforcement.

**Explicit non-decisions:** no snapshot retention executor, no SQL migration, no new HTTP route, no live Azure temporal collector (see FND-130 / GTM).

## Consequences

- **Positive:** FND-019 engineering row closes at schema and reference-diff scope.
- **Follow-up:** Operational retention policies and production graph-at-time surfaces remain owner/product decisions (**G-OPS-33**).