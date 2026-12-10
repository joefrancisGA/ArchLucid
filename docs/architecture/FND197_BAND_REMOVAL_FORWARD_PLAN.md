# FND-197 — band removal forward plan (unified → SecureNow catalog)

**Status:** Template / engineering plan — not executed in production.  
**Prerequisite:** [`fnd197-production-topology-template.v1.json`](data/fnd197-production-topology-template.v1.json)

## Current phase (dual-authoring)

- Operator tables are defined in **both** `ArchLucid.sql` and `ArchLucid.SecureNow.sql`.
- Tenant-plane DbUp migrations (e.g. `417_*`, `419_*`) still apply operator DDL on unified catalogs.
- `SecureNowPerTenantCatalogCutoverEnabled` defaults **false**.

## Cutover sequence (zero dual-write FK)

| Step | Action | Verification |
| --- | --- | --- |
| 1 | Enable per-tenant SecureNow catalog provisioning (flag + template). | `SqlSecureNowCatalogProvisioner` + resolver tests; config validator |
| 2 | Backfill: migrate operator **rows** to SecureNow catalog (logical keys only). | Disposable-SQL integration proof on throwaway databases |
| 3 | Stop writes to operator tables on unified catalog (feature gate in repositories). | Application regression + tenant isolation negatives |
| 4 | Ship tenant-plane migration dropping operator `CREATE TABLE` bands from `ArchLucid.sql`. | `UnifiedDdlSecureNowDualAuthoringContractTests` inverted or retired |
| 5 | Retire redundant tenant-plane SecureNow migrations from default tenant DbUp path. | `SqlMigrationPlanes` + migration inventory CI |

## Explicit non-goals until step 4

- Removing operator tables from unified DDL while production flag is false.
- Cross-catalog foreign keys or a second journal on the **same** database.

## FK teardown dependencies

See [`FND197_CATALOG_FK_INVENTORY.md`](FND197_CATALOG_FK_INVENTORY.md). Extractor package → `Runs` FKs must be resolved before any infra band straddles catalogs.