> **Scope:** Contributor — scoped repository reads through `AttackerSecurityStateTraceQueryService` with inventory RBAC hops.

# FND-151 slice 2 — query service inventory integration (tests)

## Scope delivered

- `AttackerSecurityStateTraceQueryServiceTests` exercises `TryGetTraceAsync`, transition evaluation, path feasibility, and path authority for validated inventory RBAC hops (including `unknown-role-actions` withhold).
- Tenant/project scope mismatch returns null without projecting hops.
- API controller test asserts `GET …/attacker-state-trace` returns `AuthorizesExecution: false`. HTTP host coverage: [FND151_SLICE3_ATTACKER_STATE_HTTP_INTEGRATION.md](FND151_SLICE3_ATTACKER_STATE_HTTP_INTEGRATION.md).

## Still open

- HTTP integration tests against in-memory API host with seeded paths.
- Live Entra effective authorization outside materialized snapshots (FND-152 long-form).

## Verification

- `AttackerSecurityStateTraceQueryServiceTests`
- `OperationalSecurityPathsControllerTests.GetAttackerStateTrace_returns_ok_without_authorizing_execution`