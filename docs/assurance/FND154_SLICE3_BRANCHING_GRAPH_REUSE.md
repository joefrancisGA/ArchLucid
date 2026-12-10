> **Scope:** Contributor — FND-154 branching reachability and nonzero state reuse.

# FND-154 slice 3 — branching graph reuse

## Scope delivered

- `AttackerSecurityStateTraceResponse.AlternateTransitions` — reachability-only edges off the stored witness path.
- `AttackerSecurityStateBoundedReachabilitySearcher` uses BFS over witness + alternate edges when alternates are present; `ReusedStateCount` increments on duplicate visit keys.
- FND-156 alignment covers `same-node-same-time-different-permits` via witness + alternate materialization.

## Still open

- Incremental incremental reuse across revisions (TB-2411 / FND-156 pipeline incremental mode parity on product traces).
- Snapshot sibling-path discovery delivered in [slice 6](FND154_SLICE6_SNAPSHOT_ALTERNATE_DISCOVERY.md); live inventory-graph alternates remain open.

## Verification

- `AttackerSecurityStateBoundedReachabilitySearcherTests`
- `AttackerSecurityStateFnd156SeedFrameAlignmentTests` (branching + revisit cases)