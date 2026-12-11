> **Scope:** ADR 0128 — FND-023 identity privilege and trust graph exchange (schema + reference delegation walk only).

# ADR 0128: FND-023 identity privilege and trust graph

- **Status:** Accepted
- **Date:** 2026-12-11

## Context

FND-016 defines topology graphs with identity and trust edge kinds. FND-020 and FND-022 model attack paths and blast radius over topology nodes. The active backlog row **FND-023** asks for workload identity, delegation, lateral-movement exposure, and trust boundaries before continuous discovery scheduling (FND-024).

Live Entra or cloud IAM authorization remains product infrastructure. This ADR closes **FND-023** at a read-only exchange graph pinned to an FND-016 `graphDocumentId`.

## Decision

Accept **`schemas/architecture/identity-privilege-trust-graph/1.0.0.schema.json`**, catalog record `architecture.identity-privilege-trust-graph`, and reference helpers in `scripts/integration/fnd023_identity_privilege_trust_graph.py`:

- `build_identity_privilege_trust_graph_document` assembles principals, grants, delegations, trust boundaries, and assessments with summaries.
- `compute_reference_lateral_movement_assessment` walks delegation edges with a hop budget.
- `build_sample_declared_graph_identity_trust_document` supports fixtures and contract tests.

**Document rules (v1.0.0):**

- Principals carry `principalKind`, optional `topologyNodeId`, and `ownerRef`.
- `privilegeGrants` bind principals to `scopeRef` and optional topology nodes with `confidence`.
- `delegations` record `crossesTrustBoundary` and optional `trustBoundaryId`.
- `lateralMovementAssessments` list reachable principals, crossed boundaries, and `exposureLevel`.
- Documents are `readOnly=true` exchange artifacts, not authorization decisions.

**Explicit non-decisions:** no Entra Graph sync, no RBAC enforcement, no mutation of topology graphs.

## Consequences

- **Positive:** FND-023 engineering row closes at schema and reference-delegation scope; FND-024 can compose on stable identity trust semantics.
- **Follow-up:** Production IAM ingestion and buyer-facing lateral-movement claims remain product and assurance owner decisions.