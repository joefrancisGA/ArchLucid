> **Scope:** ADR 0165 — FND-060 architectural decision records succession (schema only).

# ADR 0165: FND-060 architectural decision records and succession

- **Status:** Accepted
- **Date:** 2026-12-11

## Context

Independent benchmark kit (FND-059) may report **benchmark_gap**. FND-060 covers ADR ownership, knowledge transfer, and maintainability succession at planning scope only.

## Decision

Accept `schemas/architecture/architectural-decision-records-succession/1.0.0.schema.json`, catalog `architecture.architectural-decision-records-succession`, and `scripts/integration/fnd060_architectural_decision_records_succession.py`.

- `succession_gap` when benchmark kit is `benchmark_gap`.
- `succession_framework_ready` when benchmark kit is `benchmark_kit_ready`.
- `architecturalDecisionRecordsSuccessionPlanningOnly: true`.

**Non-decisions:** no automated ADR archival, no HR-owned succession workflows.

## Consequences

Low **FND-017**–**FND-060** exchange-schema spine is complete at planning scope; **TB-398** is next in the Low foundations table.