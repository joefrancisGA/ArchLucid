> **Scope:** Contributor — FND-153 trace-gap vocabulary aligned with FND-156 `coverage: false` withholding.

# FND-153 slice 3 — incomplete local view

## Scope delivered

- `AttackerSecurityStateTraceGapCodes.IncompleteLocalView` maps to **`unknown` / `coverage` / withhold** (FND-156 seed analogue).
- Other trace gaps (e.g. unresolved principal) remain **`inconclusive` / `coverage`**.
- FND-156 alignment sweep includes `coverage: false` linear frames via the gap code on synthesized traces.

## Still open

- Emitting `incomplete_local_view` from live path coverage receipts (projector still uses hop-specific gaps only).

## Verification

- `AttackerSecurityStatePathFeasibilityValidatorTests`
- `AttackerSecurityStateFnd156SeedFrameAlignmentTests`