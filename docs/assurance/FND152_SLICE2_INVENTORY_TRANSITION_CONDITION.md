> **Scope:** Contributor — FND-152 inventory-backed effective authorization on attacker transition preconditions; live Entra Graph evaluation remains open.

# FND-152 slice 2 — inventory transition conditions

## Scope delivered

- `AttackerSecurityStateTransitionInventoryConditionResolver` maps hop `InferenceSource`, `ProvenanceKind`, and RBAC edge types to `ConditionKind` without live directory calls.
- `AttackerSecurityStateTraceProjector` uses the resolver for every projected transition.
- `unknown-role-actions` privilege hops withhold (`unknown`) even when individual hop confidence is confirmed.
- Inventory RBAC assignment / data-plane / grant hops with **observed** or **derived** provenance map **`met`** when principals resolve.

## Still open

- Live effective authorization against mutable Azure RBAC outside the materialized snapshot graph.
- Symbolic FND-156 oracle alignment for inventory withhold is covered indirectly via [FND156 slice 3](FND156_SLICE3_ATTACKER_STACK_ALIGNMENT.md) (`unknown` condition ↔ `unchecked-condition` seed).
- Cross-hop role expansion and permit/grant wiring from inventory grants (FND-151 capability lifetimes).

## Verification

- `AttackerSecurityStateTransitionInventoryConditionResolverTests`
- `AttackerSecurityStateTraceProjectorTests` (inventory RBAC data-plane hop, `unknown-role-actions`, projector→evaluator / FND-153 feasibility / FND-155 authority chains)