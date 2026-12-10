> **Scope:** ADR 0121 — FND-015 rollout and rollback exchange (schema only).

> **Spine doc:** [`START_HERE.md`](../../START_HERE.md).

# ADR 0121: FND-015 rollout and rollback exchange

- **Status:** Accepted
- **Date:** 2026-12-10

## Context

IE-13 defines preflight, approval, advisory execution, and later-snapshot verification. Database recovery stays on `docs/runbooks/MIGRATION_ROLLBACK.md`. The November 2026 draft ([`docs/adr/FND-015-rollout-rollback.md`](../../adr/FND-015-rollout-rollback.md)) and `schemas/operations/rollout-rollback/1.0.0.schema.json` defined a plan document. A valid rollback strategy is not proof the rollback was tested.

## Decision

Accept **`schemas/operations/rollout-rollback/1.0.0.schema.json`**, indexed by [`schemas/operations/catalog.json`](../../../schemas/operations/catalog.json), validated by `scripts/tests/test_fnd015_rollout_rollback.py`.

**Record rules (v1.0.0):** the document can describe preflight, checkpoints, and rollback. `not-defined` rollback must block any future execution. The document does not approve or execute a rollout.

**Explicit non-decisions:** no change to deployment controls or DBA restore. `scripts/integration/fnd015_rollback_planner.py` is a reference planner over the FND-014 in-memory simulator, not a production rollback.

## Trade-offs

One plan schema keeps rollout and rollback in the same document. Accepting it does not make rollback safe. Implementing live rollback here would bypass the existing deployment and DBA controls.

## Constraints

- 1.0 deployment and migration rollback runbooks stay authoritative.
- Future execution must recheck tenant authorization, frozen pattern, independent approval, checkpoint health, and audit records.
- `not-defined` rollback blocks execution in any later adapter.

## Expected impact

**System.** Schema CI pins the plan shape. Release pipelines are unchanged.

**Security.** The document cannot authorize a rollout. Undefined rollback stays visible.

**Operations.** DBAs keep the migration restore runbook.

**Cost.** No new deployment orchestrator.

**Reliability.** Schema tests reject incomplete plans that the fixtures mark invalid. Live rollback success is not claimed.

**Teams.** Reference planner tests remain regression checks for the simulator, not a release gate.

## Consequences

- **Positive:** FND-015 engineering row closes at the exchange schema.
- **Negative:** No production rollout or rollback executor is claimed.
- **Follow-up:** An adapter only after authorization, checkpoint, and security review.
