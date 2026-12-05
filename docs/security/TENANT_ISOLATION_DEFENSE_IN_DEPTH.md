> **Scope:** Normative tenant isolation model for production — **no SQL RLS**. Do not cite RLS as a deployed control without [ADR 0037](../architecture/adrs/0037-tenant-isolation-without-rls-defense-in-depth.md).

> **Spine doc:** [`START_HERE.md`](../START_HERE.md).

# Tenant isolation — defense in depth (without RLS)

**Status:** Accepted per [ADR 0037](../architecture/adrs/0037-tenant-isolation-without-rls-defense-in-depth.md) (2026-06-06).

**Audience:** Engineers, security reviewers, architecture assessments, coding agents.

## Decision summary

| Question | Answer |
|----------|--------|
| Is SQL RLS required in production? | **No.** Removed by migration 148; do not reinstate without a new ADR. |
| What is the primary isolation mechanism? | **Database-per-tenant** (`SystemWithPerTenantCatalogs`) + connection routing. |
| What if app code omits scope predicates in SQL? | **No cross-tenant exposure** when catalog routing is correct (each paying client has a dedicated catalog). Workspace/project are **not** security boundaries within a tenant — missing predicates there are product/UX concerns, not paying-client isolation defects. |
| Are workspace/project security boundaries within a tenant? | **No** (2026-06-06). Organizational/product dimensions only; do not score within-catalog workspace/project bleed as a security gap. |
| Is `SingleCatalog` allowed in prod? | **No** — startup fail-fast in production-like hosts. |

## Layer model

```mermaid
flowchart TB
  subgraph L1["Layer B — Identity & scope"]
    JWT[Entra JWT / API key]
    SC[ScopeContext tenant workspace project]
  end
  subgraph L2["Layer C — HTTP ingress"]
    RT[Route tenant binding filter]
    IDOR[IDOR / scope integration tests]
  end
  subgraph L3["Layer A — Catalog boundary"]
    RES[ITenantDatabaseResolver]
    CAT[(Dedicated tenant SQL catalog)]
  end
  subgraph L4["Layer D — Persistence"]
    REP[Scoped Dapper repositories]
  end
  subgraph L5["Layer E — Blobs & aux"]
    BLOB[ArtifactBlobTenantPaths prefix]
  end
  JWT --> SC --> RT --> REP
  SC --> RES --> CAT
  REP --> CAT
  REP --> BLOB
```

### Layer A — Catalog boundary (primary)

- **Config:** `ArchLucid:SqlTopology:Mode=SystemWithPerTenantCatalogs`
- **Routing:** `ScopedRoutingSqlConnectionFactory`, `ITenantDatabaseResolver`, `TenantDatabaseBindings`
- **Guard:** `ProductionSafetyRules.CollectSingleCatalogDisallowedInProductionLike`
- **Docs:** [`TENANT_DATABASE_TOPOLOGY.md`](../library/TENANT_DATABASE_TOPOLOGY.md), [`TENANT_SQL_TOPOLOGY_RUNBOOK.md`](../operations/TENANT_SQL_TOPOLOGY_RUNBOOK.md)

### Layer B — Identity and typed scope

- Scope derived **once** at host boundary; deeper layers use `IScopeContextProvider` / method parameters — not raw `HttpContext` (see **ARCH001** `TenantIdentityBoundaryAnalyzer`).
- **PA / engineering matrix:** [`TENANT_IDENTITY_SINGLE_DERIVATION_CONTRACT.md`](../library/TENANT_IDENTITY_SINGLE_DERIVATION_CONTRACT.md) (**TB-999**).
- **Invariant:** [INV-001](../library/ARCHITECTURE_INVARIANTS.md#inv-001-tenant-identity-boundary)
- **Fail-closed derivation (TB-304 / ADR 0041):** On production-like hosts, `ScopeResolutionGuardMiddleware` rejects requests whose tenant/workspace/project scope is not bound to **identity claims** or an explicit **ambient job override**. Header-only and `ScopeIds.Default*` resolution return **403** unless the route is marked `[AllowUnscopedRoute]`.

#### Trusted scope sources (production-like)

| Source | Trusted? | Notes |
|--------|----------|-------|
| JWT / API-key `tenant_id`, `workspace_id`, `project_id` claims | Yes | Primary production binding |
| `AmbientScopeContext` override | Yes | Background jobs; must not use `ScopeIds.Default*` |
| `x-tenant-id` / `x-workspace-id` / `x-project-id` headers | **No** | Rejected on production-like (claims win when both present) |
| `ScopeIds.Default*` fallback | **No** | Development/CI only |

#### Allow-list contract

- **`[AllowUnscopedRoute]`** — marketing, registration, webhooks, version probe, and other legitimately scope-free controllers/actions.
- **`/internal/*` path skip** — documented fallback for operator diagnostics (still require operator auth).
- **Health / OpenAPI minimal routes** — skipped by path prefix in middleware.

- Startup: `ProductionSafetyRules.CollectScopeDerivationUnsafeInProductionLike` rejects `DevelopmentBypass` auth mode and `AllowTestActorHeaders` on production-like hosts.

### Layer C — HTTP ingress

- `{tenantId}` route binding: `RouteTenantScopeBindingFilter`
- CI: `scripts/ci/assert_route_tenant_scope_guard.py`
- Integration: `ArchLucid.Api.Tests/Security/TenantIsolationSmokeTests.cs`, route-tenant P1 batches
- **Within-tenant workspace/project posture (V1):** [`V1_WORKSPACE_PROJECT_AUTHORIZATION_POSTURE.md`](V1_WORKSPACE_PROJECT_AUTHORIZATION_POSTURE.md) — organizational scope with IDOR regression on high-value routes; not a paying-client isolation boundary.

### Layer D — Persistence

- Repositories take `ScopeContext` or explicit `tenantId` parameters where **tenant-scoped** tables are listed in [`TENANT_SCOPED_TABLES_INVENTORY.md`](../library/TENANT_SCOPED_TABLES_INVENTORY.md).
- **Build-time guard:** `TenantScopedQueryScopeBindingAnalyzer` (**ARCH006**) on `ArchLucid.Persistence` — scoped tables from [`tenant_scoped_tables.v1.json`](../../scripts/ci/data/tenant_scoped_tables.v1.json) (parity with [`TENANT_TABLE_ISOLATION_CLASSIFICATION.md`](TENANT_TABLE_ISOLATION_CLASSIFICATION.md)); see ADR **0047**.
- **Within-tenant workspace/project predicates** are optional product discipline — not a security requirement for paying-client isolation (see decision summary above).
- SQL integration tests under `ArchLucid.Persistence.Tests` (`*ScopeIsolationSqlIntegrationTests`) primarily guard **SingleCatalog dev/CI** fidelity and repository regressions; they do not substitute for the catalog boundary in production.

### Layer E — Blob and auxiliary stores

- `ArtifactBlobTenantPaths` — tenant prefix on blob keys
- Vector index / Azure AI Search / Ask / Graph-RAG: mandatory scope `$filter` + fail-closed upsert + scoped Graph-RAG expand — see [`RETRIEVAL_TENANCY_HIT_GUARANTEE_CONTRACT.md`](../library/RETRIEVAL_TENANCY_HIT_GUARANTEE_CONTRACT.md) (**TB-1001**); retrieval architecture tests

### Layer F — Platform cross-tenant (explicit exception)

- Cross-tenant rollups and internal analytics: **`PlatformCrossTenantReadAuthority`** / **`PlatformOperator`** only
- Not a substitute for product-path isolation; documented in [`INTERNAL_CROSS_TENANT_ANALYTICS.md`](../runbooks/INTERNAL_CROSS_TENANT_ANALYTICS.md)

## Explicit non-controls

- **`SESSION_CONTEXT` + RLS** — historical; see [`MULTI_TENANT_RLS.md`](MULTI_TENANT_RLS.md) for legacy design only
- **`RlsSessionContextInfrastructureHealthCheck`** — probes deprecated `TenantId` key; not evidence of active RLS
- **`SqlRowLevelSecurityBypassAmbient`** — legacy break-glass; irrelevant when RLS policies absent

## Control classification map (TB-1418)

Classify the mechanism that enforces the outcome, not the presence of a tenant field or a passing analyzer. This map applies to hosted V1 under ADR 0037. It does not change authorization, deployment configuration, or the accepted architecture. See the [M-256 buyer summary](../go-to-market/BUYER_SECURITY_PROCUREMENT_PACKET.md#tenant-isolation-structural-vs-convention-m-256) for external wording.

| Class | Scope and mechanism | What it supports | What it does not establish |
|---|---|---|---|
| **Structural** | Layer A: production product SQL uses `SystemWithPerTenantCatalogs`. A nonempty tenant scope is resolved through its catalog binding, and the connection factory refuses a tenant connection targeting the system catalog. Production-like startup rejects `SingleCatalog`. | A dedicated product SQL catalog for each paying tenant, conditional on correct identity and bindings. | It does not validate every provisioned binding, partition a shared Search index or blob container, or replace route and resource authorization. |
| **Enforced defense in depth** | Layers B and C: INV-001 derives typed scope at the host. In production-like hosts, the scope guard rejects header-only or default scope on protected routes, and the route-tenant filter checks applicable tenant route values against resolved scope. | Authenticated scope and checked ingress. | Headers are not authority. Analyzer and route-test success do not prove all entry points or catalog bindings are correct. |
| **Enforced defense in depth** | Layer E retrieval: scoped Search query filters, indexed-document scope checks, and scoped expansion on covered product paths. | Shared retrieval infrastructure applies an explicit scope check; approved platform corpus results are a separate, deliberate case. | A scope filter is not a dedicated tenant index and cannot correct a wrong upstream scope or mislabeled data. |
| **Convention with targeted guardrails** | Layer D repository predicates and scope threading, Layer E blob key prefixes, and background handlers rebinding job scope before access. ARCH006 and scoped tests cover defined cases. | Scoped product behavior and regression detection within the coverage of those checks. | A `WHERE TenantId` predicate, blob prefix, or ambient context is not a structural isolation boundary. Workspace and project are not paying-client boundaries; still enforce any authorization required by the feature. |
| **Non-control** | SQL RLS and `SESSION_CONTEXT` are not the production isolation mechanism. Migration 148 removed RLS; legacy probes and bypass symbols do not make it active. | No production RLS claim. | Do not count RLS as either the primary control or deployed defense in depth. |
| **Explicit exception** | Layer F platform rollups use explicit platform-operator authority. In catalog-routing mode, an empty tenant ID selects the system catalog, not an empty result. Legitimately scope-free and internal routes have bounded purposes. | A named system-plane or operator path, separate from tenant product access. | An empty scope is not safe by default. An exception does not authorize a paying-tenant read or waive operator authorization. |
| **Explicit exception / residual** | Demo and anonymous read paths have their own [TB-1251 contract](../library/DEMO_ANONYMOUS_READ_PLANE_CONTRACT.md). The contract distinguishes the pinned demo scope and production demo startup rule from dedicated factory/catalog wiring. `SingleCatalog` dev/CI is also a distinct posture. | A known demo scope or static sample, with production demo settings checked separately. | A scope pin, anonymous route or green dev test is not evidence that the demo connection cannot open a paying-tenant catalog. Do not mark dedicated demo isolation shipped from the contract alone. |

### Review evidence and residual owner routing

These are evidence to request, not a statement that a live deployment was audited. Route any gap to the responsible team or role for that surface.

| Review area | Evidence to request | Route gaps to |
|---|---|---|
| Paying-tenant catalog and system-plane separation | Check active bindings and distinct catalog targets for two paying tenants against the [topology contract](../library/TENANT_DATABASE_TOPOLOGY.md). Exercise tenant-to-system rejection and plane isolation using [factory tests](../../ArchLucid.Persistence.Tests/Connections/ScopedRoutingSqlConnectionFactoryUnitTests.cs) and [SQL integration tests](../../ArchLucid.Persistence.Tests/SqlTopologyPlaneIsolationSqlIntegrationTests.cs). | SQL topology and provisioning owners |
| Authenticated ingress | Check rejection of header-only/default scope and mismatched tenant routes using [scope guard tests](../../ArchLucid.Api.Tests/Security/ScopeResolutionGuardMiddlewareTests.cs) and [route binding tests](../../ArchLucid.Api.Tests/Security/RouteTenantScopeBindingFilterTests.cs). Inventory scope-free routes separately. | Host identity and API authorization owners |
| Shared retrieval and per-resource scoping | Check tenant-tagged writes, required query scope, and approved platform corpus exceptions against [TB-1001](../library/RETRIEVAL_TENANCY_HIT_GUARANTEE_CONTRACT.md). Compare SQL predicates, blob paths, and job scope against the [TB-1232 erosion inventory](../library/TENANT_DID_EROSION_AND_ENFORCEMENT_BEYOND_PREDICATES_CONTRACT.md) and [table classification](TENANT_TABLE_ISOLATION_CLASSIFICATION.md). | Retrieval, persistence, blob, or worker owners as applicable |
| Privileged and demo exceptions | Check [operator authority](../runbooks/INTERNAL_CROSS_TENANT_ANALYTICS.md) and confirm scope-free product paths cannot be used as operator access. For demo, check [production startup coverage](../../ArchLucid.Api.Tests/Startup/ProductionDemoFailFastHostIntegrationTests.cs) and ask for factory/catalog evidence before accepting a structural claim. | Platform operations and demo owners |
| External claims | Compare proposed language to ADR 0037 and the [public claim boundary](../library/PUBLIC_CLAIM_BOUNDARY_GUIDE.md#gtm-do-not-promise). TB-1419 is the separate automated wording guard. | Security architecture and GTM reviewers |

## 2026-12-05 repository and disposable SQL review

This review supports the **Implemented** evidence row for the ADR 0037 catalog boundary. It covers repository behavior and a local rehearsal using synthetic tenants on disposable SQL Server. It does not attest to a deployed environment, actual tenant bindings or credentials, or a third-party assessment.

- **Catalog routing:** [the topology SQL integration test](../../ArchLucid.Persistence.Tests/SqlTopologyPlaneIsolationSqlIntegrationTests.cs) passed without skips. The test provisions separate tenant catalogs and checks that a tenant-scoped connection does not return the other tenant's project rows.
- **Scope enforcement:** The [registry API SQL test](../../ArchLucid.Api.Tests/ApprovedArchitectureRegistrySqlIntegrationTests.cs) passed without skips with the [Architecture route mapping fix in PR #9491](https://github.com/joefrancisGA/ArchLucid/pull/9491). It verified keyed create replay, repeat retirement, and denial from the wrong project and tenant. That API result applies to the mapping fix, not to an unfixed build.
- **Repository controls:** The ADR defense-in-depth guard and all 276 table classifications passed validation. Seventeen focused isolation and evidence-pack tests passed.

For live assurance, separately verify the deployment's effective topology, active tenant bindings and scoped request behavior against the [architecture review checklist](#architecture-review-checklist). The source ADR and prior source review dates are unchanged.

## Architecture review checklist

When scoring tenant isolation **do not** ask “is RLS enabled?” Instead verify:

1. Production topology is `SystemWithPerTenantCatalogs` (config + startup rules).
2. Binding provisioning marks tenants active only after catalog migrate + mirror.
3. Route-tenant and IDOR tests pass; ARCH001 and ARCH006 analyzers enabled on product assemblies.
4. No product code path uses system catalog connection for tenant-scoped reads without explicit design.
5. Cross-tenant admin endpoints require platform operator authority.

**Do not** treat missing workspace/project SQL predicates or within-catalog single-key lookups as paying-client isolation defects.

### Catalog-binding verification (automated)

| Control | Location | Test coverage |
|---------|----------|---------------|
| `SingleCatalog` banned in Production/Staging | `ProductionSafetyRules.CollectSingleCatalogDisallowedInProductionLike` | `ArchLucid.Api.Tests/ArchLucidConfigurationRulesTests` (`CollectErrors_WhenProductionAndSingleCatalogTopology_*`) |
| Per-tenant connection resolution | `TenantDatabaseResolver`, `TenantDatabaseBindings` | `ArchLucid.Persistence.Tests/TenantDatabaseResolverUnitTests` |
| Tenant-scoped request must not hit system catalog | `ScopedRoutingSqlConnectionFactory`, `SqlCatalogRoutingGuard` | `ScopedRoutingSqlConnectionFactoryUnitTests`, `SqlTopologyPlaneIsolationSqlIntegrationTests` |
| ADR 0037 wiring drift guard | Architecture tests | `ArchLucid.Architecture.Tests/TenantIsolationDefenseInDepthArchitectureTests` |

## Related ADRs and migrations

- [ADR 0037](../architecture/adrs/0037-tenant-isolation-without-rls-defense-in-depth.md) — **current decision**
- [`redirects.md`](../redirects.md#historical-adrs-removed-2026-08-02) — ADR 0003 (SQL RLS) removed 2026-08-02
- `148_RemoveRowLevelSecurity.sql` — DDL removal
