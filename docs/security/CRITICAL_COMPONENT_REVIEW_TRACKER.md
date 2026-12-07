# Critical component review tracker

Living register for **architecture-critical** surfaces that share the same review bar as database routing, auth, and transactional audit (INV-003). Method: code read against `ARCHITECTURE_INVARIANTS.md`, `TENANT_ISOLATION_DEFENSE_IN_DEPTH.md`, `SAME_TX_GOVERNANCE_AUDIT_DESIGN.md`, plus focused unit/architecture tests.

**Status legend:** `not_started` | `in_review` | `pass_with_notes` | `finding_open` | `remediated`

| Wave | Component | Invariants | Primary files | Tests (scoped) | Status | Notes |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | SQL catalog routing | INV-001 | `ScopedRoutingSqlConnectionFactory.cs`, `SqlCatalogRoutingGuard.cs`, `CatalogGuardedTenantDatabaseResolver.cs` | `SqlCatalogRoutingGuardUnitTests` (9), `ScopedRoutingSqlConnectionFactoryUnitTests` (2) | pass_with_notes | Per-tenant mode: empty `TenantId` opens **control-plane** catalog; tenant opens resolver CS with `RequireTenantProductCatalog`. Guard is **Initial Catalog** equality only — correct per ADR 0037. Resolver decorator repeats guard for workers that bypass factory. |
| 1 | Scope resolution guard (HTTP) | INV-001, TB-304 | `ScopeResolutionGuardMiddleware.cs`, `ScopeResolutionGuard.cs` | `ScopeResolutionGuard*` + middleware tests (subset of Api security suite, 104 filtered) | pass_with_notes | Prod/staging-like only. `AllowCrossTenantRoute` does **not** skip middleware (only `AllowUnscopedRoute`). Probe path normalization preserves `..` segments. |
| 1 | Route tenant binding | TB-276 | `RouteTenantScopeBindingFilter.cs` | Same Api filter suite | pass_with_notes | Forbids `{tenantId}` route ≠ ambient scope; no `/internal/` carve-out; platform deletion policy skip documented. |
| 1 | Unit of work (SQL) | INV-003 (SAME_TX) | `DapperArchLucidUnitOfWork.cs`, `DapperArchLucidUnitOfWorkFactory.cs` | `DapperArchLucidUnitOfWork*` (when run) | pass_with_notes | `SupportsExternalTransaction => true` enables enlisted audit+dbo commit. `CommitAsync` ignores `CancellationToken` (sync ADO); dispose rolls back if pending. |
| 1 | Durable audit retry | INV-003, TB-954 | `DurableAuditLogRetry.cs` | `DurableAuditLogRetryTests` (20) | pass_with_notes | `LogOrThrowAsync` fail-closed vs `TryLogAsync` best-effort; architecture tests police Required types. |
| 2 | Production startup safety | INV-005 | `ProductionSafetyRules.cs`, `ArchLucidConfigurationRules.cs` | Host validation / architecture tests | not_started | SingleCatalog ban, demo bypass, scope derivation in prod-like hosts. |
| 2 | Entra / API-key auth + scope claims | INV-001 | Auth handlers, claim → scope binding | Api auth tests | not_started | |
| 2 | Manifest finalize / commit orchestration | INV-003 | Application manifest services | Application + integration tests | not_started | |
| 2 | LLM budget reserve/settle | INV-004 | Capabilities.Cost | Core/Application tests | not_started | |
| 2 | Idempotency + inbound webhooks | INV-009, INV-015 | Webhook pipelines | Contract tests | not_started | |
| 2 | Blob + Search tenant scope | Layer E | Storage/retrieval | Integration tests | not_started | |
| 2 | Job ambient scope | INV-001 | Background workers | Worker tests | not_started | |
| 2 | Identity admin (SCIM / roles) | Authz | Identity modules | Security tests | not_started | |
| 2 | Execution mode honesty | INV-002 | Execution mode gates | Architecture tests | not_started | |

## Wave 1 verification (2026-12-07)

Commands run on Cloud Agent (default branch tip after fetch):

```bash
dotnet test ArchLucid.Persistence.Tests --filter 'FullyQualifiedName~SqlCatalogRoutingGuardUnitTests'
dotnet test ArchLucid.Persistence.Tests --filter 'FullyQualifiedName~ScopedRoutingSqlConnectionFactory'
dotnet test ArchLucid.Api.Tests --filter 'FullyQualifiedName~ScopeResolutionGuard|FullyQualifiedName~RouteTenantScopeBindingFilter'
dotnet test ArchLucid.Core.Tests --filter 'FullyQualifiedName~DurableAuditLogRetryTests'
```

All reported **Passed** (9 + 2 + 104 + 20 tests).

## Residual risks (wave 1 — track, not defects)

1. **Empty tenant + per-tenant topology** routes to system catalog by design; callers must not perform tenant-plane mutations without bound scope (enforced in prod by scope guard + route filter).
2. **SingleCatalog** (dev/CI) skips catalog-inequality throws at routing — production-like hosts must fail startup via `ProductionSafetyRules` (wave 2).
3. **Catalog guard** does not validate server/host identity — misconfigured resolver connection strings remain an operational risk (documented in TENANT_ISOLATION_DEFENSE_IN_DEPTH).

## Next actions

- Complete **wave 2** rows in table order.
- Log any `finding_open` rows in `docs/ACTIVE_TECHNICAL_BACKLOG.md` or a dedicated security backlog row with repro + invariant ID.
- Re-run scoped tests after any remediation.