> **Scope:** Contributor — FND-151–155 evidence-path stack vs FND-156 seed-frame expectations (no fixture edits).

# FND-156 slice 3 — attacker stack alignment receipts

## Scope delivered

- `AttackerSecurityStateFnd156SeedFrameAlignmentTests` maps selected `symbolic-worlds.json` frames into FND-151 traces and asserts FND-153 feasibility (and FND-154/155 on feasible seeds) match each frame's `expected` block.
- Seed coverage: **incompatible-identity**, **verified-handoff** (feasible + permit-not-transferable), **conditional-or-denied** (unknown + not-met), **bounded-search** (`truncated` budget withhold).
- Inventory-style `unknown` transition traces align with **unchecked-condition** seed expectations (FND-152 slice 2 metaphor).

## Still open

- Hop **begin/end** and **scope** checks are enforced via [FND-152 slice 3](FND152_SLICE3_TEMPORAL_SCOPE_TRANSITION_CHECKS.md).
- `coverage: false` linear frames align via [FND-153 slice 3](FND153_SLICE3_INCOMPLETE_LOCAL_VIEW.md).
- Branching-graph witness frames align via [FND-154 slice 3](FND154_SLICE3_BRANCHING_GRAPH_REUSE.md) and `AttackerSecurityStateFnd156SeedFrameAlignmentTests` branching path-feasibility, bounded-search, and authority sweeps (all witness frames in `symbolic-worlds.json`).
- Live inventory hop projection receipts (distinct from symbolic JSON).

## Automated linear coverage sweep

`MemberData` enumerates every `coverage: true` linear-chain frame in `symbolic-worlds.json` (minus documented exclusions) for path feasibility and budget reachability checks.

## Verification

- `AttackerSecurityStateFnd156SeedFrameAlignmentTests`