> **Scope:** ADR 0126 — FND-021 control and policy knowledge graph exchange (schema + reference summary only).

# ADR 0126: FND-021 control and policy knowledge graph

- **Status:** Accepted
- **Date:** 2026-12-11

## Context

FND-016 defines enterprise topology graphs. FND-020 defines attack-path hop representation over those graphs. The active backlog row **FND-021** asks for control coverage, compliance mappings, exceptions, and ownership before data sensitivity modeling (FND-022).

ArchLucid already ships policy packs and governance workflows in product code; this ADR does not absorb those persistence models. It closes **FND-021** at a read-only exchange graph that links controls, policies, compliance requirements, coverage bindings, and exceptions to topology target references.

## Decision

Accept **`schemas/architecture/control-policy-knowledge-graph/1.0.0.schema.json`**, catalog record `architecture.control-policy-knowledge-graph`, and reference helpers in `scripts/integration/fnd021_control_policy_knowledge_graph.py`:

- `build_control_policy_knowledge_graph_document` assembles documents with computed summaries.
- `enrich_summary_against_topology` flags unresolved `topologyTargetRef` values against an optional FND-016 graph.
- `build_sample_declared_graph_knowledge_document` supports fixtures and contract tests.

**Document rules (v1.0.0):**

- Controls carry `controlKind`, `lifecycleStatus`, and `ownerRef`; policies reference `policyPackRef` and version strings.
- `complianceMappings` tie `frameworkId` + `requirementRef` to `controlId`.
- `coverageBindings` bind controls to topology targets with `coverageStatus` and per-binding `confidence`.
- `exceptions` record approved waivers with `ownerRef` and optional `expiresAt`.
- Documents are `readOnly=true` exchange artifacts, not enforcement decisions.

**Explicit non-decisions:** no policy pack SQL schema changes, no PDP or compliance score publishing, no automatic control implementation verification against live Azure APIs.

## Consequences

- **Positive:** FND-021 engineering row closes at schema and reference-summary scope; FND-022 can reference stable coverage bindings.
- **Follow-up:** Production policy engine integration and buyer-facing compliance claims remain product and assurance owner decisions.