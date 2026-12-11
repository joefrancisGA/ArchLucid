> **Scope:** ADR 0138 — FND-033 change conflict and concurrency manager exchange (schema only).

# ADR 0138: FND-033 change conflict and concurrency manager

- **Status:** Accepted
- **Date:** 2026-12-11

## Context

Remediation autonomy (FND-030–032) enables staged and approved change intents. The active backlog row **FND-033** asks for a **change conflict and concurrency manager**: detect concurrent edits, stale baselines, merge needs, and cancellation guidance.

This ADR closes **FND-033** at a read-only **manager document** that records change intents, derived conflict findings, and advisory resolution recommendations linked to FND-032 policy envelopes—without distributed locks, production merges, or workflow cancellation side effects.

## Decision

Accept **`schemas/architecture/change-conflict-concurrency-manager/1.0.0.schema.json`**, catalog record `architecture.change-conflict-concurrency-manager`, and reference evaluation in `scripts/integration/fnd033_change_conflict_concurrency_manager.py`.

**Manager rules (v1.0.0):**

- `changeIntents` carry `baseRevision`, `proposedRevision`, and `status`.
- Stale baselines are intents whose `baseRevision` is below `currentHeadRevision`.
- Concurrent edits are multiple `pending` intents sharing the same `resourceScope`.
- `resolutionRecommendations` suggest `refresh_baseline`, `merge`, or `cancel` actions.
- `advisoryOnly: true` on every document.

**Explicit non-decisions:** no optimistic locking service, no automatic three-way merge execution, and no live workflow engine integration.

## Consequences

- **Positive:** FND-033 engineering row closes at conflict-reporting schema scope; downstream rows can reference stable finding kinds.
- **Follow-up:** Runtime concurrency control remains owner-authorized platform work outside this exchange.