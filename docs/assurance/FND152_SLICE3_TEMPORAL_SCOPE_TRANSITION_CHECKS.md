> **Scope:** Contributor — FND-152 hop validity windows and path-scope consistency aligned with FND-156 symbolic semantics.

# FND-152 slice 3 — temporal validity and scope checks

## Scope delivered

- `AttackerSecurityStateTransitionEvaluator` rejects transitions when `current.Tick` falls outside `[ValidFromTick, ValidToTick)` when the window is explicit (`ValidToTick > ValidFromTick`).
- Path scope is taken from the first transition's `ScopeKey`; later hops with a different scope contradict (`transition_scope_mismatch`).
- FND-153 maps both failure reasons to `no-compatible-state` for reporting parity with FND-156 seed frames.
- FND-156 linear alignment sweep re-includes `non-overlapping-validity` and `wrong-scope` frames.

## Still open

- Projector-sourced validity windows from inventory hop timestamps (today uses hop-ordinal windows on evidence paths).
- Branching-graph bounded reachability (`ReusedStateCount` on diamonds).

## Verification

- `AttackerSecurityStateTransitionEvaluatorTests`
- `AttackerSecurityStateFnd156SeedFrameAlignmentTests` (full linear sweep)