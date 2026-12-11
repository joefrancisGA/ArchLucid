> **Scope:** Contributor draft for FND-018 topology reconciliation. Acceptance lives in ADR 0123.

# ADR FND-018 — Declared vs observed topology reconciliation

**Superseded for acceptance status by** [ADR 0123](../architecture/adrs/0123-fnd-018-topology-reconciliation.md) (**Accepted** 2026-12-11).

## Decision

Define `architecture.topology-reconciliation` v1.0.0 reports that compare two FND-016 ontology graphs and classify nodes and edges with explicit drift and uncertainty outcomes.

## Non-goals

Production reconciliation schedulers, HTTP APIs, and graph mutation are out of scope for the schema-only slice.