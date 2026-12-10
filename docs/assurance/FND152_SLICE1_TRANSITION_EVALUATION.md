> **Scope:** Contributor — engineering slice for FND-152 transition evaluation over FND-151 traces; inventory-backed RBAC remainder is out of scope here.

# FND-152 slice 1 — deterministic transition evaluation

## Scope delivered

- Outcome vocabulary: `supported`, `unsupported`, `contradicted`, `unverified` on each transition and as a chain rollup.
- `AttackerSecurityStateTransitionEvaluator` replays FND-151 traces with:
  - `identity_actor_mismatch` when a hop claims a different actor than the current state (FND-156 incompatible-identity pattern).
  - Evidenced handoff when `NextPrincipalId != PrincipalId` with known evidence; permits reset across handoff (FND-156 permit-not-transferable slice).
  - `projection_gap_blocks_support` when FND-151 projection gaps remain on a hop.
- `TryGetTraceEvaluationAsync` on `IAttackerSecurityStateTraceQueryService`.
- API: `GET /v1/operational-security/paths/{pathId}/attacker-state-transition-evaluation` (`AuthorizesExecution` false).

## Still open

- Live Azure RBAC / effective authorization against inventory role assignments (reuse `CapabilityToFlow` / reachability evaluators).
- Whole-path feasibility (FND-153), traversal bounds (FND-154), authority gates on findings (FND-155).
- FND-156 product/mode pipeline receipts.

## Verification

- `AttackerSecurityStateTransitionEvaluatorTests` (symbolic incompatible-identity, verified-handoff, permit transfer, projection gap).
- Controller test for evaluation endpoint.