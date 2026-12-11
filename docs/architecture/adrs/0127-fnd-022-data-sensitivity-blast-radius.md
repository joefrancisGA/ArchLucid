> **Scope:** ADR 0127 — FND-022 data sensitivity and blast-radius exchange (schema + reference traversal only).

# ADR 0127: FND-022 data sensitivity and blast-radius model

- **Status:** Accepted
- **Date:** 2026-12-11

## Context

FND-016 defines topology graphs with `data_flow` and `depends_on` edges. FND-021 defines control coverage bindings to topology targets. The active backlog row **FND-022** asks for classifications, data flows, dependency impact, and safety-critical services before identity privilege graphs (FND-023).

Production blast-radius analytics and buyer-facing sensitivity claims remain separate product tracks. This ADR closes **FND-022** at a read-only exchange document pinned to an FND-016 `graphDocumentId`.

## Decision

Accept **`schemas/architecture/data-sensitivity-blast-radius/1.0.0.schema.json`**, catalog record `architecture.data-sensitivity-blast-radius`, and reference helpers in `scripts/integration/fnd022_data_sensitivity_blast_radius.py`:

- `build_data_sensitivity_blast_radius_document` assembles classifications, flows, assessments, and summaries.
- `extract_data_flows_from_topology` maps ontology `data_flow` / `depends_on` edges.
- `compute_reference_blast_radius_assessment` performs bounded downstream traversal for fixtures.
- `build_sample_declared_graph_blast_radius_document` supports contract tests.

**Document rules (v1.0.0):**

- `sensitivityTier` and `sensitivityCarried` use `public`, `internal`, `confidential`, `restricted`, `unknown`.
- Classifications include `safetyCritical` boolean per topology `nodeId`.
- Blast-radius assessments list `impactedNodeIds` and `impactLevel` with optional `safetyCriticalServiceCount`.
- Documents are `readOnly=true` exchange artifacts, not runtime impact scores.

**Explicit non-decisions:** no DLP integration, no automatic classification from live Azure APIs, no mutation of FND-016 graphs.

## Consequences

- **Positive:** FND-022 engineering row closes at schema and reference-traversal scope; FND-023 can compose on stable sensitivity tiers.
- **Follow-up:** Production blast-radius engines and regulatory labeling remain product and assurance owner decisions.