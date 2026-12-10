> **Scope:** Contributor — FND-154 incremental bounded-reachability reuse (product traces).

# FND-154 slice 4 — incremental execution reuse

## Scope delivered

- `AttackerSecurityStateBoundedReachabilityExecutionDigest` hashes trace inputs (witness + alternates, gaps, goal, budget).
- `AttackerSecurityStateBoundedReachabilityIncrementalContext` stores the last digest/response; matching replay sets `PriorExecutionReused` without re-expanding.
- Parallels FND-156 pipeline incremental frame reuse; TB-2411 checkpoint wiring remains V2 backlog.

## Still open

- Analysis-recovery checkpoints persisting incremental context across requests (TB-2411).
- Request-scoped wiring is delivered in [slice 5](FND154_SLICE5_REQUEST_SCOPED_INCREMENTAL.md); cross-request checkpoints remain open.

## Verification

- `AttackerSecurityStateBoundedReachabilitySearcherTests`