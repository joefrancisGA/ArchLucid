> **Scope:** Contributor — FND-154 incremental bounded-reachability reuse (product traces).

# FND-154 slice 4 — incremental execution reuse

## Scope delivered

- `AttackerSecurityStateBoundedReachabilityExecutionDigest` hashes trace inputs (witness + alternates, gaps, goal, budget).
- `AttackerSecurityStateBoundedReachabilityIncrementalContext` stores the last digest/response; matching replay sets `PriorExecutionReused` without re-expanding.
- Parallels FND-156 pipeline incremental frame reuse; TB-2411 checkpoint wiring remains V2 backlog.

## Still open

- Analysis-recovery checkpoints persisting incremental context across requests (TB-2411).
- Automatic incremental context on `AttackerSecurityStateTraceQueryService` (explicit context only today).

## Verification

- `AttackerSecurityStateBoundedReachabilitySearcherTests`