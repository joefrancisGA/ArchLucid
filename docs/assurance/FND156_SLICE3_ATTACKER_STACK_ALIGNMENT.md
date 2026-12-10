> **Scope:** Contributor — FND-151–155 evidence-path stack vs FND-156 seed-frame expectations (no fixture edits).

# FND-156 slice 3 — attacker stack alignment receipts

## Scope delivered

- `AttackerSecurityStateFnd156SeedFrameAlignmentTests` maps selected `symbolic-worlds.json` frames into FND-151 traces and asserts FND-153 feasibility (and FND-154/155 on feasible seeds) match each frame's `expected` block.
- Seed coverage: **incompatible-identity**, **verified-handoff** (`known-handoff`), **conditional-or-denied** (`unchecked-condition`).

## Still open

- Full-world automated alignment for every frame (today: representative seed subset).
- Live inventory hop projection receipts (distinct from symbolic JSON).

## Verification

- `AttackerSecurityStateFnd156SeedFrameAlignmentTests`