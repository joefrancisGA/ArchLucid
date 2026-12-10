> **Scope:** Contributor — scoped repository reads through `AttackerSecurityStateTraceQueryService` with inventory RBAC hops.

# FND-151 slice 2 — query service inventory integration (tests)

## Scope delivered

- `AttackerSecurityStateTraceQueryServiceTests` exercises `TryGetTraceAsync`, transition evaluation, path feasibility, bounded reachability (via authority path), and path authority for a validated two-hop inventory RBAC path.
- Tenant/project scope mismatch returns null without projecting hops.
- API controller test asserts `GET …/attacker-state-trace` returns `AuthorizesExecution: false`.

## Still open

- HTTP integration tests against in-memory API host with seeded paths.
- Live Entra effective authorization outside materialized snapshots (FND-152 long-form).

## Verification

- `AttackerSecurityStateTraceQueryServiceTests`
- `OperationalSecurityPathsControllerTests.GetAttackerStateTrace_returns_ok_without_authorizing_execution`