> **Scope:** Named integration contract for a future Architecture vs SecureNow **catalog** split (**TB-2401** / **OP-08**). Internal engineering only — not a buyer or operator document.

# Product-line catalog integration contract

**Status:** Published 2026-12-04 (**TB-2401** integration-contract phase).  
**Machine-readable:** [`data/product-line-catalog-split-contract.json`](data/product-line-catalog-split-contract.json)  
**Peers:** [`TECH_BACKLOG_TB2400_INDEX.md`](../library/TECH_BACKLOG_TB2400_INDEX.md), [`OPTION_PRESERVING_API_SPLIT_COMPOSER_PROMPTS.md`](OPTION_PRESERVING_API_SPLIT_COMPOSER_PROMPTS.md), ADR 0037, [`SQL_SCRIPTS.md`](../library/SQL_SCRIPTS.md)

## Problem

Two HTTP hosts on one `ArchLucid.sql` make the shared schema the unversioned API between product lines. Splitting tables without a contract invites cross-product foreign keys, dual-write “temporary” FKs, and violation of the **one DDL file per database** rule.

## Current state (unchanged in production)

- **One** product DDL file per tenant catalog: `ArchLucid.Persistence/Scripts/ArchLucid.sql` (+ system plane `ArchLucid.System.sql`).
- **One** DbUp journal per database; **one** migrator process.
- **Tenant** isolation remains ADR 0037 `SystemWithPerTenantCatalogs` — not a product-line boundary.
- **Product line** on the wire is enforced by capability map + route gate (**OP-01**–**OP-04**); **TB-2400** proves a facade-only second host compiles — it does **not** split SQL.

## Integration mechanisms (required for any split)

Cross-product references use **only**:

1. **Integration events** (`com.archlucid.integration-events.v1` and documented internal types) — see [`INTEGRATION_EVENTS_AND_WEBHOOKS.md`](../library/INTEGRATION_EVENTS_AND_WEBHOOKS.md).
2. **Logical keys** — `TenantId`, `RunId`, `ManifestHash`, `SnapshotId` as opaque correlators in read models, not cross-database FKs.
3. **Anti-corruption read models** — each product owns its write model; consumers project via ports in Core/Contracts (`SecureNowProductBoundaryTests` class).

## Prohibited patterns

- Cross-database foreign keys.
- Dual-write “temporary” FKs between product tables during migration.
- A second `SchemaVersions` journal against the same catalog from two hosts.
- `Migrations/SecureNow/` or `ArchLucid.SecureNow.sql` without `physicalCatalogSplitAuthorized: true` in the contract JSON (CI-enforced).
- SQL RLS as the product-line boundary (tenant isolation stays ADR 0037).

## Table bands (inventory summary)

| Band | After authorized split | Capability | Product line |
| --- | --- | --- | --- |
| Platform identity | Shared catalog | platform | both |
| Authority / architecture runs | Architecture catalog | authority | architecture |
| Infra evidence (inventory, remediation) | Shared or replicated | infra-evidence | both |
| Governance | Shared catalog | governance | both |
| SecureNow operator tables | SecureNow catalog when authorized | infra-evidence / governance | security |

Representative authority chain tables (`Runs`, `ContextSnapshots`, `GraphSnapshots`, `FindingsSnapshots`, `GoldenManifests`) stay on the **architecture** catalog band. SecureNow ingest and posture tables must not add FKs to `dbo.Runs` after split; they hold snapshot identifiers and event correlation.

Full band list and examples: contract JSON `tableBands`.

## Migration plan (zero dual-write FK)

| Phase | Dual-write FK | Outcome |
| --- | --- | --- |
| **1 — Contract (shipped)** | No | This document + JSON + CI guard + architecture tests |
| **2 — Authorization** | No | Owner sets `physicalCatalogSplitAuthorized: true` after ADR/backlog pickup |
| **3 — Cutover** | No | Add `ArchLucid.SecureNow.sql`; migrate bands; verify FK removal; separate journals per DB |

No phase authorizes “just for now” FKs across catalogs.

## Enforcement

- `scripts/ci/check_tb2401_product_line_catalog_contract.sh`
- `ArchLucid.Architecture.Tests` — `ProductLineCatalogSplitContractTests`

## What this contract does not do

- It does **not** add `ArchLucid.SecureNow.sql`, split DbUp folders, or change connection strings (`physicalCatalogSplitAuthorized` remains `false` until phase 2).
- It does **not** deploy a second production API host (**TB-2400** is compile-check only).
- It does **not** change INV-006 or buyer-facing claims of separate SecureNow data planes.