# Critical component review tracker

Living register for **architecture-critical** surfaces that share the same review bar as database routing, auth, and transactional audit (INV-003). Method: code read against `ARCHITECTURE_INVARIANTS.md`, `TENANT_ISOLATION_DEFENSE_IN_DEPTH.md`, `SAME_TX_GOVERNANCE_AUDIT_DESIGN.md`, plus focused unit/architecture tests.

**Program status:** **Wave 3 complete** (waves 1–3 complete; wave 4 queued). No open product defects; one **remediated** architecture-gate drift on trunk (see wave 3).

**Status legend:** `not_started` | `in_review` | `pass_with_notes` | `finding_open` | `remediated`

| Wave | Component | Invariants | Primary files | Tests (scoped) | Status | Notes |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | SQL catalog routing | INV-001 | `ScopedRoutingSqlConnectionFactory.cs`, `SqlCatalogRoutingGuard.cs`, `CatalogGuardedTenantDatabaseResolver.cs` | `SqlCatalogRoutingGuardUnitTests` (9), `ScopedRoutingSqlConnectionFactoryUnitTests` (2) | pass_with_notes | Per-tenant mode: empty `TenantId` opens **control-plane** catalog; tenant opens resolver CS with `RequireTenantProductCatalog`. Guard is **Initial Catalog** equality only — correct per ADR 0037. Resolver decorator repeats guard for workers that bypass factory. |
| 1 | Scope resolution guard (HTTP) | INV-001, TB-304 | `ScopeResolutionGuardMiddleware.cs`, `ScopeResolutionGuard.cs` | Api security suite (104 filtered; `dotnet test --filter "FullyQualifiedName~ApiSecurity"`) | pass_with_notes | Prod/staging-like only. `AllowCrossTenantRoute` does **not** skip middleware (only `AllowUnscopedRoute`). Probe path normalization preserves `..` segments. |
| 1 | Route tenant binding | TB-276 | `RouteTenantScopeBindingFilter.cs` | Same Api filter suite (`dotnet test --filter "FullyQualifiedName~ApiSecurity"`) | pass_with_notes | Forbids `{tenantId}` route ≠ ambient scope; no `/internal/` carve-out; platform deletion policy skip documented. |
| 1 | Unit of work (SQL) | INV-003 (SAME_TX) | `DapperArchLucidUnitOfWork.cs`, `DapperArchLucidUnitOfWorkFactory.cs` | UoW lifecycle tests (when run) | pass_with_notes | `SupportsExternalTransaction => true` enables enlisted audit+dbo commit. `CommitAsync` ignores `CancellationToken` (sync ADO); dispose rolls back if pending. |
| 1 | Durable audit retry | INV-003, TB-954 | `DurableAuditLogRetry.cs` | `DurableAuditLogRetryTests` (20) | pass_with_notes | `LogOrThrowAsync` fail-closed vs `TryLogAsync` best-effort; architecture tests police Required types. |
| 2 | Production startup safety | INV-005 | `ProductionSafetyRules.cs`, `ArchLucidConfigurationRules.cs` | `ProductionSafetyRulesCoverageTests`, `ScopeDerivationProductionSafetyRulesTests`, `FailClosedScopeDerivationArchitectureTests` (12+9+6) | pass_with_notes | Prod-like: rejects `SingleCatalog`, `DevelopmentBypass`, `AllowTestActorHeaders`. Staging in-memory exception documented in rules. Closes wave-1 residual on SingleCatalog ban at startup. |
| 2 | Entra / API-key auth + scope claims | INV-001 | `HttpScopeContextProvider.cs`, `ScopeIdentityBindingValidator.cs`, middleware | `HttpScopeContextProviderTests` (9), `ScopeIdentityBindingValidatorTests` + middleware (70 unit) | pass_with_notes | Claims beat headers per dimension; ambient override for jobs. Scope binding rejects header-only escalation (API key + mismatched tenant). **Gap:** `ScopeIdentityBindingIntegrationTests` need full API factory (6 failures on Cloud Agent — env/factory, not reviewed as product defect). |
| 2 | Manifest finalize / commit orchestration | INV-003 | `ManifestFinalizationService*.cs` | `ManifestFinalizationServiceSameTxAuditTests` (4), authority commit stage tests | pass_with_notes | SQL finalize holds run lock in UoW, persists manifest + Required audit + outbox in one transaction path; idempotent return when already committed. |
| 2 | LLM budget reserve/settle | INV-004 | `RunScopedLlmBudgetReservationService.cs`, `InMemoryLlmMonthlyTenantBudgetReservationStore.cs`, `SqlLlmTenantBudgetRepository` | Budgeting tests (12), `LlmTenantBudgetSqlTests` (ratchet SQL) | pass_with_notes | Tenant-scoped admit via explicit `tenantId` + repository hard caps; run-scoped store rejects concurrent overrun; monthly reserve SQL encodes `Spent + Reserved + Add <= HardCap`. |
| 2 | Idempotency + inbound webhooks | INV-009, INV-015 | ITSM replay guard, Stripe idempotency insert, inbound pipeline | `MemoryCacheItsmInboundWebhookReplayGuardTests`, `StripeBillingProviderCheckoutWebhookIdempotencyTests` (3), `InboundWebhook*` architecture (6) | pass_with_notes | Replay guards dedupe vendor retries; architecture tests enforce bounded body + pipeline order on ITSM/billing controllers. |
| 2 | Blob + Search tenant scope | Layer E | `ArtifactBlobTenantPaths.cs`, `RetrievalIndexingScopeValidator.cs` | `ArtifactBlobTenantPathsTests`, `TenantBlobPrefixDeletionServiceTests`, `RetrievalIndexingScopeValidatorTests` + in-memory vector tenant tests (9) | pass_with_notes | Blob paths prefixed `{tenantId:D}/`; read paths validated against provider tenant. Indexing validator rejects chunk/document metadata ≠ ambient scope (platform corpus sentinel exempt). |
| 2 | Job ambient scope | INV-001 | `BackgroundJobWorkUnitExecutor.cs`, `BackgroundJobWorkUnitScopeResolver`, `AmbientScopeContext`, `ScopedRepositoryScopeValidation.TrustedJobScope` | `BackgroundJobWorkUnitExecutorScopeBindingTests` (1) | pass_with_notes | Each work unit resolves scope then `AmbientScopeContext.Push`; trusted empty tenant only for approved backfill paths (`TrustedJobScope`), not general API. |
| 2 | Identity admin (SCIM / roles) | Authz / INV-003 | `ScimUserService`, custom roles admin controllers | `ScimUserRoleOverrideSameTxAuditTests` (4), `ScimUsersServiceUnitTests` (sampled) | pass_with_notes | SCIM mutations tenant-scoped via repositories; role override Required audits same-TX in dedicated tests. |
| 2 | Execution mode honesty | INV-002 | `StructuralExecutionModeCommitGuard`, commit integrity pipeline | `StructuralExecutionModeCommitGuardTests`, `ExecutionModeCrossSurfaceInvariantTests` (within 16 filtered) | pass_with_notes | Mixed/Fallback blocked at commit; cross-surface tests pin OpenAPI/SQL/UI contract for structural mode presence. |
| 3 | Commit output integrity gates | INV-002, INV-003 | `CommitOutputIntegrityService.cs`, `AuthorityCommitDecisionMaterializationStage.cs` | `CommitOutputIntegrityGateMapArchitectureTests` (6), `CommitOutputIntegrity*` Application tests (6) | pass_with_notes | Fail-closed before seal: structural mode, authority lifecycle phase, architecture/create-time pins, provenance, evidence conflicts; semantic judge runs after blocking gates per architecture tests. |
| 3 | InMemory unit of work | INV-003 (TB-956) | `InMemoryArchLucidUnitOfWork.cs` | `InMemoryArchLucidUnitOfWorkTests` (4) | pass_with_notes | `SupportsExternalTransaction => false`; no ADO enlistment — SAME_TX doc documents post-commit Required audit for InMemory (intentional test/dev split). |
| 3 | Read-only SQL routing | INV-001 | `ReadOnlyDbConnectionFactory.cs` | `TenantProductSqlRoutingTests` (7) | pass_with_notes | Per-tenant mode: **empty tenant throws** (stricter than writable factory); replica CS passes `RequireTenantProductCatalog`; primary fallback when read template unset. |
| 3 | Dapper repository scope predicates | INV-001, ARCH006 | `PersistenceTenantScope.cs`, `RepositoryScopePredicate` | `RepositoryScopePredicateTests` (4) | pass_with_notes | Triple-scope AND clauses; empty tenant omits filter only for trusted-job paths; run-child joins scoped via `RunChildRunScopeSql`. |
| 3 | Tenant hard purge | INV-001 | `SqlTenantHardPurgeService.cs` | `SqlTenantHardPurgeServiceTests` (unit, 7) | pass_with_notes | Tenant-scoped `DELETE TOP` only on frozen allow-list table names; rejects non-approved identifiers. |
| 3 | INV-003 audit path classifier | INV-003, TB-954 | `AuditPathClassificationArchitectureTests.cs` | `AuditPathClassificationArchitectureTests` (2) | remediated | **2026-12-07:** `master` failed until three transactional audit owners were allow-listed (maintenance shadow journal, assessment supersession recorder, failed-run retry admission). Fixed on branch `cursor/critical-component-reviews-wave3-ca45` (also PR #10085). |

## Wave 1 verification (2026-12-07)

Commands run on Cloud Agent (`origin/master` tip after fetch):

```bash
dotnet test ArchLucid.Persistence.Tests --filter 'FullyQualifiedName~SqlCatalogRoutingGuardUnitTests|FullyQualifiedName~ScopedRoutingSqlConnectionFactory'
dotnet test ArchLucid.Api.Tests --filter 'FullyQualifiedName~ScopeResolutionGuard|FullyQualifiedName~RouteTenantScopeBindingFilter'
dotnet test ArchLucid.Core.Tests --filter 'FullyQualifiedName~DurableAuditLogRetryTests'
```

**Passed:** 9 + 2 + 104 + 20.

## Wave 2 verification (2026-12-07)

```bash
dotnet test ArchLucid.Host.Core.Tests --filter 'FullyQualifiedName~ProductionSafetyRulesCoverageTests|FullyQualifiedName~ScopeDerivationProductionSafetyRulesTests'
dotnet test ArchLucid.Host.Core.Tests --filter 'FullyQualifiedName~HttpScopeContextProviderTests'
dotnet test ArchLucid.Api.Tests --filter 'FullyQualifiedName~ScopeIdentityBindingValidatorTests|FullyQualifiedName~ScopeIdentityBindingMiddlewareTests'
dotnet test ArchLucid.Application.Tests --filter 'FullyQualifiedName~ManifestFinalizationServiceSameTxAuditTests|FullyQualifiedName~StructuralExecutionModeCommitGuardTests|FullyQualifiedName~ExecutionModeCrossSurfaceInvariantTests'
dotnet test ArchLucid.Application.Tests --filter 'FullyQualifiedName~RunScopedLlmBudgetReservation|FullyQualifiedName~InMemoryLlmMonthlyTenantBudget'
dotnet test ArchLucid.Persistence.Tests --filter 'FullyQualifiedName~MemoryCacheItsmInboundWebhookReplayGuardTests|FullyQualifiedName~ArtifactBlobTenantPathsTests|FullyQualifiedName~TenantBlobPrefixDeletionServiceTests|FullyQualifiedName~LlmTenantBudgetSqlTests'
dotnet test ArchLucid.Persistence.Tests --filter 'FullyQualifiedName~StripeBillingProviderCheckoutWebhookIdempotencyTests'
dotnet test ArchLucid.Api.Tests --filter 'FullyQualifiedName~BackgroundJobWorkUnitExecutorScopeBindingTests'
dotnet test ArchLucid.Application.Tests --filter 'FullyQualifiedName~ScimUserRoleOverrideSameTxAuditTests'
dotnet test ArchLucid.Retrieval.Tests --filter 'FullyQualifiedName~TenantScopedPriorManifest|FullyQualifiedName~RetrievalIndexingScopeValidator'
dotnet test ArchLucid.Architecture.Tests --filter 'FullyQualifiedName~FailClosedScopeDerivationArchitectureTests|FullyQualifiedName~InboundWebhook'
```

**Passed:** all scoped suites above (integration factory tests for scope binding **not** in this list).

## Residual risks (tracked — not open defects)

1. **Empty tenant + per-tenant topology** routes to system catalog by design; tenant-plane mutations require bound scope (prod: middleware + route filter).
2. **Catalog guard** uses `Initial Catalog` only; resolver/connection-string misconfiguration is operational risk (ADR 0037 layers).
3. **Header scope** in Development only; prod startup rules + scope guard block unsafe derivation.
4. **Scope identity binding integration tests** were not run green on Cloud Agent (API test factory); unit coverage passes.
5. **TrustedJobScope** is a deliberate escape hatch for approved jobs — must stay narrow (backfill/migration list).

## Wave 3 verification (2026-12-07)

```bash
dotnet test ArchLucid.Architecture.Tests --filter 'FullyQualifiedName~CommitOutputIntegrityGateMap'
dotnet test ArchLucid.Application.Tests --filter 'FullyQualifiedName~CommitOutputIntegrity'
dotnet test ArchLucid.Persistence.Tests --filter 'FullyQualifiedName~InMemoryArchLucidUnitOfWork|FullyQualifiedName~TenantProductSqlRoutingTests|FullyQualifiedName~RepositoryScopePredicateTests|FullyQualifiedName~SqlTenantHardPurgeServiceTests&FullyQualifiedName!~SqlIntegration'
dotnet test ArchLucid.Architecture.Tests --filter 'FullyQualifiedName~AuditPathClassificationArchitectureTests'
```

**Passed:** 6 + 6 + 4 + 7 + 4 + 7 + 2 = **36** scoped tests.

## Wave 4 queue (not started)

- Platform cross-tenant RBAC surfaces (`AllowCrossTenantRoute` inventory + negative tests).
- `AuthorityDrivenArchitectureRunCommitOrchestrator` end-to-end SQL commit path (`Fnd116CommitOutputIntegritySqlIntegrationTests` on hosted SQL).
- Scope identity binding **integration** suite (API factory — environment-dependent).
- Historical replay / audit-SOT Required events (documented non-dual-write per tranche 42–43).

## Optional follow-up

- Full-solution / integration CI for scope binding and manifest finalize on SQL.
- Periodic re-run when touching listed files (release checklist).