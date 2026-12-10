> **Scope:** Contributor — FND-154 branching reachability and nonzero state reuse.

# FND-154 slice 3 — branching graph reuse

## Scope delivered

- `AttackerSecurityStateTraceResponse.AlternateTransitions` — reachability-only edges off the stored witness path.
- `AttackerSecurityStateBoundedReachabilitySearcher` uses BFS over witness + alternate edges when alternates are present; `ReusedStateCount` increments on duplicate visit keys.
- FND-156 alignment covers `same-node-same-time-different-permits` via witness + alternate materialization.

## Still open

- Incremental incremental reuse across revisions (TB-2411 / FND-156 pipeline incremental mode parity on product traces).
- Automatic alternate-edge discovery from stored path search graphs (alternates are explicit today).

## Verification

- `AttackerSecurityStateBoundedReachabilitySearcherTests`
- `AttackerSecurityStateFnd156SeedFrameAlignmentTests` (branching + revisit cases)