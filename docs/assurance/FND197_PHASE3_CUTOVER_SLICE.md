# FND-197 phase 3 — cutover slice (engineering)

**Date:** 2026-12-10  
**Prerequisite:** Phase 2 authorized ([`FND197_PHASE2_OWNER_AUTHORIZATION.md`](FND197_PHASE2_OWNER_AUTHORIZATION.md))

## Delivered in this slice

- **Migration plane:** `SqlMigrationPlanes.IsSecureNowPlaneScript`; tenant plane excludes `Migrations/SecureNow/**`.
- **Migrator:** `DatabaseMigrator.RunSecureNow` (separate journal; no greenfield `001`–`050` baseline on SecureNow catalog).
- **Scripts:** `Migrations/SecureNow/001_SecureNowCatalog_JournalAnchor.sql`; `ArchLucid.SecureNow.sql` bootstrap unchanged from phase 2 scaffold.
- **Config:** `ArchLucid:SqlTopology:DevelopmentSecureNowConnectionString` — optional dev/integration second catalog.
- **Startup:** `ArchLucidPersistenceStartup.TryRunSecureNowCatalogMigrationsAndBootstrapAsync` (DbUp then `ArchLucid.SecureNow.sql`).
- **Tests:** `SqlMigrationPlanesTests`, `SecureNowCatalogDdlContractTests`.
- **Inventory:** [`FND197_CATALOG_FK_INVENTORY.md`](../architecture/FND197_CATALOG_FK_INVENTORY.md).

### Slice 6 (2026-12-10)

- **Workflow:** `.github/workflows/fnd197-product-line-catalog-split.yml` — `disposable-two-catalog-sql` job (Docker SQL Server + `run_fnd197_disposable_two_catalog_verify.sh`); static job runs `check_fnd197_product_line_catalog_split.sh`.
- **Local/CI SQL env:** `ARCHLUCID_SQL_TEST` (canonical persistence integration variable).

### Slice 5 (2026-12-10)

- **Live disposable SQL:** `Fnd197DisposableTwoCatalogSqlIntegrationTests` — two throwaway catalogs, separate journals (tenant vs `RunSecureNowProductLineCatalog`), `ArchLucid.SecureNow.sql` bootstrap, insert/read `SecureNowCollectionRuns` on SecureNow catalog only, zero `dbo.Runs` FK on SecureNow tables.
- **CI:** wired into `check_fnd197_product_line_catalog_split.sh` (Skips when no SQL Server; set `ARCHLUCID_SQL_TEST` for live execution).
- **Migration hygiene:** removed duplicate `001_SecureNowProductLineCatalog_Anchor.sql` (single `001_SecureNowCatalog_JournalAnchor.sql` anchor).

### Slice 4 (2026-12-10)

- **`ISecureNowProductLineSqlConnectionFactory`:** catalog isolation via `SqlCatalogRoutingGuard.RequireSecureNowProductLineCatalog` when `PhysicalProductLineCatalogSplitEnabled`.
- **Provision:** `EnsureCatalogExistsAsync` before SecureNow product-line bootstrap on tenant catalog provisioning.
- **Tests:** `SecureNowProductLineSqlConnectionFactoryTests`.

### Slice 3 (2026-12-10)

- **Production template:** [`fnd197-production-topology-template.v1.json`](../architecture/data/fnd197-production-topology-template.v1.json) — config flag, naming, Terraform env placeholders (not wired in prod).
- **Resolver / provisioner:** `ISecureNowTenantCatalogConnectionResolver`, `ISqlSecureNowCatalogProvisioner` (no-op unless `SecureNowPerTenantCatalogCutoverEnabled`).
- **Tenant provision hook:** `SqlTenantSqlCatalogProvisioner` invokes SecureNow provision after tenant `MarkActive` when cutover enabled.
- **Validation:** `SqlTopologySecureNowCutoverRules` — template required; dev connection string mutually exclusive with cutover flag.
- **CI:** `check_fnd197_disposable_catalog_contract.py`; `UnifiedDdlSecureNowDualAuthoringContractTests`.
- **Plan:** [`FND197_BAND_REMOVAL_FORWARD_PLAN.md`](../architecture/FND197_BAND_REMOVAL_FORWARD_PLAN.md).

### Slice 2 (2026-12-10)

- **Operator manifest:** [`fnd197-securenow-operator-tables.v1.json`](../architecture/data/fnd197-securenow-operator-tables.v1.json) — four greenfield bootstrap tables; posture tables deferred (shared inventory FKs).
- **`ArchLucid.SecureNow.sql`:** parity for `SecureNowCollectionTriggerClaims` and `SecureNowCapacityLeases` (migrations `417` / `419` definitions).
- **Tests:** `SecureNowOperatorTableInventoryTests`, `ArchLucidRunsForeignKeyInventoryTests` (27 `dbo.Runs` FK names pinned).

## Not claimed

- Production topology still uses unified `ArchLucid.sql` when `DevelopmentSecureNowConnectionString` is unset.
- SecureNow tables **not** removed from unified DDL.
- **FND-197** active backlog row remains until full band cutover and closeout criteria in [`MODULAR_DEPLOYMENT_REVIEW.md`](../architecture/MODULAR_DEPLOYMENT_REVIEW.md).

## Local exercise (optional second catalog)

Point `ArchLucid:SqlTopology:DevelopmentSecureNowConnectionString` at an empty SQL database on the same server as dev tenant catalog; API startup runs SecureNow DbUp + bootstrap only on that catalog.