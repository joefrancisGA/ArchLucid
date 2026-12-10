> **Scope:** Contributor — FND-153 composition over FND-152 slice 2 inventory-projected traces (tests only).

# FND-153 slice 2 — inventory trace feasibility

## Scope delivered

- End-to-end tests: **projector → path feasibility validator** on inventory RBAC hops with `ConditionKind.met`.
- `unknown-role-actions` projected hops yield **unknown** feasibility with withhold gate (no authoritative exposure claim).

## Still open

- Toxic-combination runners, alternate paths, and FND-154 incomplete-search composition receipts.

## Verification

- `AttackerSecurityStateTraceProjectorTests` (`Feasibility_after_project_inventory_rbac_chain_is_model_supported_at_goal`, `Feasibility_after_unknown_role_actions_hop_is_unknown_without_authorizing`)