> **Scope:** Contributor — engineering slice for FND-153 path feasibility and witness composition; symbolic FND-156 receipts are documented separately.

# FND-153 slice 1 — whole-path feasibility composition

## Scope delivered

- Composes FND-152 transition evaluation into path-level `feasible` / `infeasible` / `unknown` / `inconclusive` results with `model-supported` vs `withhold` gates (FND-156 vocabulary).
- Reproducible witness chain (`ViaTransitionId`, node, principal, tick, permit) for supported prefixes.
- Weakest-hop guard: non-`Confirmed` per-hop structural confidence → `unknown` / `conditional` without claiming feasibility.
- Trace projection gaps → `inconclusive` / `coverage`.
- `TryGetPathFeasibilityAsync` with optional `goalNodeId` (defaults to final hop `ToNodeId`).
- API: `GET /v1/operational-security/paths/{pathId}/attacker-state-path-feasibility?goalNodeId=…`

## Still open

- Toxic-combination and existing path runners as additional composition inputs.
- Alternate feasible paths, bounded search incompleteness (FND-154), authority on findings (FND-155).
- FND-156 product/mode pipeline receipts.

## Verification

- `AttackerSecurityStatePathFeasibilityValidatorTests`
- Controller test for feasibility query forwarding