> **Scope:** ADR 0123 — FND-018 declared vs observed topology reconciliation exchange (schema + reference reconciler only).

> **Spine doc:** [`START_HERE.md`](../../START_HERE.md).

# ADR 0123: FND-018 declared vs observed topology reconciliation

- **Status:** Accepted
- **Date:** 2026-12-11

## Context

FND-016 accepted `architecture.topology-graph-ontology` v1.0.0 as the shared enterprise topology vocabulary. Architecture authorship graphs and SecureNow inventory captures still arrive as separate declared and observed projections. The active backlog row **FND-018** asks for evidence reconciliation, drift, and uncertain edges before temporal history (FND-019) and attack-path modeling (FND-020).

**Naming note:** `scripts/integration/fnd018_failure_containment.py` and related **resilience** reference modules are a separate historical FND-018 track. This ADR means **topology reconciliation** in the 2.0 foundations table only.

## Decision

Accept **`schemas/architecture/topology-reconciliation/1.0.0.schema.json`**, catalog record `architecture.topology-reconciliation`, contract tests, and reference function `reconcile_topology_ontology_graphs` in `scripts/integration/fnd018_topology_reconciliation.py`.

**Report rules (v1.0.0):**

- Reports are scoped, `readOnly=true` exchange documents with deterministic inputs (`declaredGraphDocumentId`, `observedGraphDocumentId`) and per-node / per-edge outcomes: `aligned`, `drift`, `declared_only`, `observed_only`, `uncertain`.
- Join policy records ordered node correlation keys: `canonicalResourceId`, `nativeAnchorRef`, `nodeId`.
- Drift carries explicit field-level `driftDetails`; uncertain outcomes are retained when correlation or endpoint mapping is ambiguous.
- Summary counters must match outcome lists. A reconciliation report is not authorization and does not prove absence of undeclared attack surface.

**Explicit non-decisions:** no always-on reconciliation job; no new HTTP route; no mutation of persisted graphs; no live ingest (FND-017 / **G-OPS-31**); no temporal diff engine (FND-019).

## Trade-offs

Shipping the exchange schema and reference reconciler lets cross-product readers share one drift vocabulary without production jobs. The cost is that reference join rules are conservative and may mark ambiguous inventory/architecture pairs `uncertain` rather than forcing alignment.

## Constraints

- Input graphs must already validate as FND-016 ontology documents.
- Tenant/workspace/project scope must match across inputs.
- Release-first: schema, catalog, Python contract tests, and documentation only.

## Expected impact

**System.** CI pins reconciliation outcome semantics. Runtime persistence unchanged.

**Security.** Drift and uncertainty stay visible; aligned outcomes do not upgrade provenance.

**Operations.** No new scheduled workloads.

**Cost.** Path-filtered Python tests only.

**Reliability.** Missing observed edges remain `observed_only` or `declared_only`, not proof of safety.

## Consequences

- **Positive:** FND-018 engineering row closes at exchange-schema and reference-reconciler scope.
- **Negative:** Production services do not automatically emit reconciliation reports.
- **Follow-up:** Live reconciler wiring and FND-117 joined overlays remain GTM or later authorized batches (**G-OPS-31**, **G-OPS-32**, **G-OPS-33**).