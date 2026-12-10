> **Scope:** Contributor-reference engineering closeout for delivered FND-197 physical SecureNow product-line catalog split; not production cutover runbook or brownfield data migration.

# FND-197 engineering closeout — product-line catalog cut

**Backlog:** FND-197 (Medium 2.0 modular deployment foundations)  
**Owner authorization:** Physical split authorized in `product-line-catalog-split-contract.json` (2026-12-10).  
**Review:** [`docs/architecture/MODULAR_DEPLOYMENT_REVIEW.md`](../architecture/MODULAR_DEPLOYMENT_REVIEW.md)

## Delivered scope

- `ArchLucid.Persistence/Scripts/ArchLucid.SecureNow.sql` (generated; no cross-catalog FKs to `Runs` / inventory tables).
- SecureNow DbUp plane: `ArchLucid.Persistence/Migrations/SecureNow/*` with `DatabaseMigrator.RunSecureNowProductLineCatalog`.
- Table manifest: `docs/architecture/data/product-line-catalog-securenow-tables.v1.json`.
- Runtime routing: `ISecureNowProductLineSqlConnectionFactory` and `ITenantSecureNowCatalogDatabaseResolver` (delegates to tenant catalog until `ArchLucid:SqlTopology:PhysicalProductLineCatalogSplitEnabled=true`).
- Tenant provisioning applies SecureNow bootstrap + migrator when split flag and template are set (`SqlTenantSqlCatalogProvisioner`).
- Generator: `scripts/ci/build_archlucid_securenow_schema_sql.py`.
- CI: `scripts/ci/check_fnd197_product_line_catalog_split.sh`; live SQL rehearsal `scripts/ci/run_fnd197_disposable_two_catalog_verify.sh` (workflow `fnd197-product-line-catalog-split.yml`).
- Disposable proof: static `scripts/ci/check_fnd197_disposable_catalog_contract.py`; live SQL `Fnd197DisposableTwoCatalogSqlIntegrationTests` (SkippableFact when no persistence SQL connection string).

## Configuration

| Key | Purpose |
| --- | --- |
| `ArchLucid:SqlTopology:PhysicalProductLineCatalogSplitEnabled` | `true` routes SecureNow-operator SQL to the SecureNow catalog. |
| `ArchLucid:SqlTopology:SecureNowTenantCatalogConnectionStringTemplate` | Required when split is enabled (per-tenant topology). |
| `ArchLucid:SqlTopology:SecureNowLogicalDatabaseSuffix` | Default `_SecureNow` appended to architecture logical DB name. |

## Verification

```bash
bash scripts/ci/check_fnd197_product_line_catalog_split.sh
# Optional live disposable proof (requires SQL Server):
# export ARCHLUCID_SQL_TEST='Server=...;Database=master;...'
dotnet test ArchLucid.Persistence.Tests/ArchLucid.Persistence.Tests.csproj -c Release -p:NuGetAudit=false \
  --filter "FullyQualifiedName~Fnd197DisposableTwoCatalogSqlIntegrationTests"
```

## Out of scope / follow-on

- **Brownfield data migration** from a unified tenant catalog to the SecureNow catalog (operator-run; not automated in this row).
- **Trimming** SecureNow-band `CREATE` batches from `ArchLucid.sql` (architecture greenfield still includes legacy bands until a dedicated cutover migration session).
- **`AnalysisStageRecovery`** remains on the architecture tenant catalog (shared with authority recovery); only `SecureNowAnalysisRecoveryJobs` and operator tables move with split enabled.