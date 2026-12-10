> **Scope:** Contributor — engineering slice for FND-154 bounded reachability on evidence-path traces; symbolic graph search for FND-156 uses a separate evaluator.

# FND-154 slice 1 — bounded state-keyed reachability

## Scope delivered

- Visit keys include **node, principal, tick, and permitUntil** (not node alone).
- `AttackerSecurityStateBoundedReachabilitySearcher` replays FND-151 traces with a **transition-attempt budget**; exhaustion yields `SearchComplete=false`, `IncompleteReasonCode=budget`, and FND-153 feasibility **withheld** as `unknown`/`budget` (not infeasible).
- Metrics: `ExpandedStateCount`, `ReusedStateCount` when an identical visit key is seen again.
- `TryGetBoundedReachabilityAsync` and `GET …/attacker-state-bounded-reachability?goalNodeId=&maxExpansions=` (default 64, max 256).
- `EvaluateSingleTransition` exposed for stepwise replay.

## Still open

- Graph branching, incremental reuse across revisions, checkpoint integration (TB-2411 / analysis recovery).
- Full incremental-vs-full equivalence receipts for FND-156.

## Verification

- `AttackerSecurityStateBoundedReachabilitySearcherTests`
- Controller budget forwarding test
- Slice 2 contradiction early-stop: [FND154_SLICE2_CONTRADICTION_EARLY_STOP.md](FND154_SLICE2_CONTRADICTION_EARLY_STOP.md)