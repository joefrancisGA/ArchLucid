> **Scope:** Contributor — engineering closeout for FND-152 transition evaluation slices 1–3 on branch `cursor/fnd152-engineering-closeout-6436`.

# FND-152 engineering closeout — attacker transition evaluation

**Status:** Engineering **delivered** for slices 1–3 (deterministic replay, inventory transition conditions, temporal validity and path scope).

## Shipped

| Slice | Delivered |
| --- | --- |
| **1** | `AttackerSecurityStateTransitionEvaluator`; outcome vocabulary (`supported`, `unsupported`, `contradicted`, `unverified`); `TryGetTraceEvaluationAsync`; `GET …/attacker-state-transition-evaluation` |
| **2** | `AttackerSecurityStateTransitionInventoryConditionResolver`; projector maps RBAC hops to `ConditionKind`; `unknown-role-actions` withhold |
| **3** | Hop tick windows `[ValidFromTick, ValidToTick)`; path `ScopeKey` consistency; FND-153 / FND-156 parity for validity and scope failures |

All surfaces pin **`AuthorizesExecution: false`**.

Slice docs: [`FND152_SLICE1_TRANSITION_EVALUATION.md`](FND152_SLICE1_TRANSITION_EVALUATION.md), [`FND152_SLICE2_INVENTORY_TRANSITION_CONDITION.md`](FND152_SLICE2_INVENTORY_TRANSITION_CONDITION.md), [`FND152_SLICE3_TEMPORAL_SCOPE_TRANSITION_CHECKS.md`](FND152_SLICE3_TEMPORAL_SCOPE_TRANSITION_CHECKS.md).

## Verification (representative)

- `AttackerSecurityStateTransitionEvaluatorTests` (identity mismatch, handoff, permit non-transfer, projection gap, tick window, scope mismatch)
- `AttackerSecurityStateTransitionInventoryConditionResolverTests`
- `AttackerSecurityStateTraceProjectorTests` (inventory RBAC conditions; projector → evaluator chains with FND-153 / FND-155)
- `AttackerSecurityStateFnd156SeedFrameAlignmentTests` (linear sweep including non-overlapping-validity and wrong-scope frames)
- `OperationalSecurityPathsControllerTests.GetAttackerStateTransitionEvaluation_returns_ok_when_evaluation_present`
- `AttackerSecurityStateTraceHttpTests` (JWT-local route for transition evaluation)

## Owner / follow-on

- Live Azure Entra / ARM effective authorization outside the materialized inventory snapshot (GTM / long-form; not an open engineering slice).
- Cross-hop role expansion and permit/grant wiring from inventory grants (FND-151 capability lifetimes).
- Projector-sourced validity windows from inventory hop timestamps (today uses hop-ordinal windows on evidence paths).
- Branching-graph bounded reachability (`ReusedStateCount` on diamonds) — tracked under FND-154 slice 3, not FND-152.