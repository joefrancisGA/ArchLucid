# FND-197 phase 2 — owner authorization (engineering record)

**Date:** 2026-12-10  
**Gate:** `physicalCatalogSplitAuthorized: true` (TB-2401 phase 2)

## Owner decision

Product owner approved physical product-line catalog split groundwork on 2026-12-10. Recorded in [ADR 0113](../architecture/adrs/0113-tb2401-physical-catalog-split-authorized.md).

## Delivered in this phase

- Contract JSON phase advanced to `physical-split-authorized`.
- [`ArchLucid.Persistence/Scripts/ArchLucid.SecureNow.sql`](../../ArchLucid.Persistence/Scripts/ArchLucid.SecureNow.sql) — initial securenow-operator tables (greenfield bootstrap slice).
- [`ArchLucid.Persistence/Migrations/SecureNow/README.md`](../../ArchLucid.Persistence/Migrations/SecureNow/README.md) — migrator wiring deferred.
- TB-2401 CI and architecture tests updated for authorized phase.

## Not claimed (FND-197 still open)

- Removing SecureNow bands from `ArchLucid.sql` on existing tenants.
- Second connection string / `DatabaseMigrator.RunSecureNow` wiring.
- Data cutover or separate production catalogs.
- FND-197 engineering row removal from `ACTIVE_TECHNICAL_BACKLOG.md`.

## Phase 3 follow-up

Band migration plan, FK inventory, migrator split, and disposable-SQL cutover proofs per [`MODULAR_DEPLOYMENT_REVIEW.md`](../architecture/MODULAR_DEPLOYMENT_REVIEW.md) FND-197 section.