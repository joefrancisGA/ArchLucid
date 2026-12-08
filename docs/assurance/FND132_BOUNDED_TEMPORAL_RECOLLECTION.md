# FND-132 bounded temporal recollection

The internal runner consumes the [existing temporal recollection plan](TEMPORAL_EVIDENCE_DECISION_BOUNDARY.md) and an already authorized, read-only callback for one exact project snapshot and requirement. It does not create cloud jobs or derive authority from received evidence. Its candidate view is temporary and cannot overwrite the retained snapshot or source observations.

A fresh read must preserve the resource version and the scoped monotonic generation across collection and bind the exact resource assertion. Equal versions alone cannot rule out a change that reverted. The existing assessor still requires independently supported, overlapping effective intervals. Plans, a fresh read, and repeat observations are not proof of continuity. The callback must use an authoritative source for its version and generation bounds.

Unknown, partial, stale or unstable responses consume attempts. A throttled, out-of-scope, late or exhausted read does not establish a conclusion. Cancellation bounds the caller's wait. The callback must also cooperate with cancellation to stop any downstream work. The existing hosted Azure collector accepts subscription or management-group scope, not an individual resource assertion, so no automatic production binding is added. A real binding needs an authorized targeted reader with consistency provenance, not a full-scope fallback.

Tests cover a supported refresh, fair retry ordering, version and generation disagreement, missing journal support, stale evidence, partial coverage, throttling, foreign responses, elapsed budget, and caller cancellation.

Temporal evidence accepts retained hop references up to the existing 512-character storage limit. Resource-version and assertion-key limits do not change. A reference is identity only and does not establish provenance, continuity, or authoritative validity by itself.

## Engineering closeout (2026-12-07)

Product wiring lands in `InventorySnapshotTemporalReconciliation` (inventory materialize) and `RetainedPathTemporalReconciliation` (intended-reachability persist) with immutable `TemporalSnapshotReconciliationReceipt` records and the default declining refresh seam. Full detail: [FND132 engineering closeout](FND132_ENGINEERING_CLOSEOUT.md). Live per-assertion Azure reads: **G-ASSURANCE-44**.
