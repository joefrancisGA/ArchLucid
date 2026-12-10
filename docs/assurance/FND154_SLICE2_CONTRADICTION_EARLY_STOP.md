> **Scope:** Contributor — FND-154 search termination semantics when FND-152 replay contradicts mid-trace.

# FND-154 slice 2 — contradiction early stop

## Scope delivered

- Bounded reachability search **stops replay** when `EvaluateSingleTransition` yields no `StateAfter` (contradicted / unsupported), then runs whole-path FND-153 feasibility on the original trace.
- Tests ratchet **`ReusedStateCount == 0`** on linear symbolic traces (reuse remains for future branching / incremental search).

## Still open

- Graph branching and nonzero `ReusedStateCount` on diamond revisits.
- Checkpoint / incremental reuse (TB-2411).

## Verification

- `AttackerSecurityStateBoundedReachabilitySearcherTests` (`Search_stops_on_contradicted_transition_without_exceeding_budget`, `ReusedStateCount` on sufficient-budget case)