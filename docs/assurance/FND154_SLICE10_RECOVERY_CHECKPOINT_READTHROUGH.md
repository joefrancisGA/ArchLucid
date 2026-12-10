> **Scope:** Contributor — analysis-recovery checkpoint read-through for bounded reachability.

# FND-154 slice 10 — recovery checkpoint read-through

## Scope delivered

- `AttackerSecurityStateBoundedReachabilityRecoveryCheckpointReader` loads succeeded `attacker-state` stage checkpoints when `AnalysisRecoveryFenceContext` scope matches.
- Scoped `AttackerSecurityStateBoundedReachabilityExecutionCache` composes process memory (singleton) with recovery read-through; hydrated entries warm the memory cache.
- Cache keys include `snapshotId` for recovery stage addressing (`RunId` = snapshot, stage = `bounded-reachability:{pathId}`).

## Still open

- Lease-gated checkpoint writes from API or worker stages (CompleteAsync without active recovery session).
- Distributed cache / multi-instance memory coherence.

## Verification

- `AttackerSecurityStateBoundedReachabilityRecoveryCheckpointReaderTests`
- Expanded `AttackerSecurityStateFnd156SeedFrameAlignmentTests` branching authority and reuse-state sweep