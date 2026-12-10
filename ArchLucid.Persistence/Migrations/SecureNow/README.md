# SecureNow catalog DbUp scripts (TB-2401 phase 3)

`Migrations/SecureNow/*.sql` will hold **incremental** migrations for databases bootstrapped from `Scripts/ArchLucid.SecureNow.sql`.

**Current state:** Folder placeholder only. `DatabaseMigrator` still applies tenant migrations from `Migrations/*.sql` to the unified architecture catalog. A follow-on FND-197 phase 3 slice will:

1. Embed `Migrations/SecureNow/*.sql` separately from tenant-plane migrations.
2. Run them only against connection strings bound to the SecureNow product catalog.
3. Keep **one** `SchemaVersions` journal per database.

Do not add cross-database foreign keys. See [`docs/architecture/PRODUCT_LINE_CATALOG_INTEGRATION_CONTRACT.md`](../../../docs/architecture/PRODUCT_LINE_CATALOG_INTEGRATION_CONTRACT.md).