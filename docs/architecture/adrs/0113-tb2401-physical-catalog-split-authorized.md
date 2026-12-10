> **Scope:** ADR 0113 — Owner authorization for TB-2401 physical product-line catalog split (phase 2).

> **Spine doc:** [`START_HERE.md`](../../START_HERE.md).

# ADR 0113: Physical product-line catalog split authorized

- **Status:** Accepted
- **Date:** 2026-12-10
- **Owner decision:** Product owner approved physical DDL split groundwork on 2026-12-10 (conversation record).

## Context

[FND-195](../../assurance/FND195_ENGINEERING_CLOSEOUT.md)–[FND-199](../../assurance/FND199_ENGINEERING_CLOSEOUT.md) delivered replaceable-unit, boot-proof, vendor-neutral port, and hosting-mode guardrails. **TB-2401 phase 1** froze the integration contract ([`PRODUCT_LINE_CATALOG_INTEGRATION_CONTRACT.md`](../PRODUCT_LINE_CATALOG_INTEGRATION_CONTRACT.md)) with `physicalCatalogSplitAuthorized: false`. **FND-197** remained blocked on phase 2 owner authorization.

Production continues to use **one** tenant catalog (`ArchLucid.sql`) and **one** DbUp journal per database (ADR 0037 unchanged). This ADR does **not** authorize dual-write foreign keys, SQL RLS as a product-line boundary, or a second `SchemaVersions` journal on the current unified catalog.

## Decision

Authorize **TB-2401 phase 2**: set `physicalCatalogSplitAuthorized` to **true** and advance `tb2401Phase` to **`physical-split-authorized`** in [`product-line-catalog-split-contract.json`](../data/product-line-catalog-split-contract.json).

**Target topology (phase 3 cutover):**

| Surviving database | DDL file | Journal | Table bands |
| --- | --- | --- | --- |
| Architecture + shared platform/governance/infra (current default) | `ArchLucid.sql` | Existing tenant `SchemaVersions` | platform-identity, authority-architecture, infra-evidence-shared (default), governance-shared |
| SecureNow product catalog (when provisioned per tenant) | `ArchLucid.SecureNow.sql` | Separate `SchemaVersions` on that database only | securenow-operator band; logical keys to authority via integration events |

Cross-product references remain **integration events** and **logical keys** (`TenantId`, `RunId`, `ManifestHash`, `SnapshotId`) — no cross-database FKs.

## Trade-offs

**Gains:** Engineering may add `ArchLucid.SecureNow.sql` and `Migrations/SecureNow/` under CI guardrails; phased extraction of SecureNow-only DDL without pretending the unified catalog is already split.

**Sacrifices:** Each tenant that provisions a second catalog adds operational cost (second always-on SQL floor for in-tenant installs). Existing deployments stay on unified DDL until an explicit phase 3 migration session moves bands and connection wiring.

## Constraints

- INV-006 and ADR 0104 unchanged: no mandatory second production API host from this ADR alone.
- FND-197 engineering closeout requires phase 3 deliverables (separate journals, FK removal, migrator/connection wiring) — not implied by this authorization alone.
- Agent sessions must not flip this flag without owner approval; this ADR records the 2026-12-10 approval.

## Expected impact

**Security:** Split reduces cross-product blast radius of a bad migration once cutover completes; until then unified catalog behavior is unchanged.

**Operations:** Second catalog is opt-in per deployment topology; hosted default remains single catalog until operations adopt split.

**Teams:** Phase 3 work streams by table band per contract JSON; FK inventory (e.g. extractor packages → `Runs`) must be resolved before moving bands that today share FKs.

## Consequences

- **Positive:** FND-197 phase 2 gate cleared; CI allows SecureNow DDL artifacts when flag is true.
- **Negative:** Phase 3 table moves, data migration, and `DatabaseMigrator` multi-catalog wiring remain open.
- **Follow-up:** Complete FND-197 phase 3; update [`MODULAR_DEPLOYMENT_REVIEW.md`](../MODULAR_DEPLOYMENT_REVIEW.md) when cutover lands.