# SecureNow catalog DbUp scripts (TB-2401 phase 3)

`Migrations/SecureNow/*.sql` will hold **incremental** migrations for databases bootstrapped from `Scripts/ArchLucid.SecureNow.sql`.

**Current state:** `001_SecureNowCatalog_JournalAnchor.sql` is embedded; `DatabaseMigrator.RunSecureNow` applies only this folder. Tenant-plane `Migrations/*.sql` excludes `SecureNow`. Optional dev host config `ArchLucid:SqlTopology:DevelopmentSecureNowConnectionString` runs SecureNow DbUp + `ArchLucid.SecureNow.sql` bootstrap at API startup.

**Remaining:** Production binding template, band table extraction from unified `ArchLucid.sql`, and data cutover — see [`docs/assurance/FND197_PHASE3_CUTOVER_SLICE.md`](../../../docs/assurance/FND197_PHASE3_CUTOVER_SLICE.md).

Do not add cross-database foreign keys. See [`docs/architecture/PRODUCT_LINE_CATALOG_INTEGRATION_CONTRACT.md`](../../../docs/architecture/PRODUCT_LINE_CATALOG_INTEGRATION_CONTRACT.md).