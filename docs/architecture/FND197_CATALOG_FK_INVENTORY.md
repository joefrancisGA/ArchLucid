# FND-197 — cross-catalog foreign-key inventory (working)

**Status:** Phase 3 in progress (2026-12-10).  
**Contract:** [`PRODUCT_LINE_CATALOG_INTEGRATION_CONTRACT.md`](PRODUCT_LINE_CATALOG_INTEGRATION_CONTRACT.md)

## Confirmed examples (must become logical keys before band cut)

| Child (today) | Parent | Notes |
| --- | --- | --- |
| `dbo.AzureExtractorPackages` | `dbo.Runs` | `FK_AzureExtractorPackages_Runs` — cited in modular deployment review |
| `dbo.CloudInventoryExtractorPackages` | `dbo.Runs` | `FK_CloudInventoryExtractorPackages_Runs` |

## SecureNow consolidated DDL (`ArchLucid.SecureNow.sql`)

Current scaffold tables (`SecureNowCollectionRuns`, `SecureNowAnalysisRecoveryJobs`) use scoped PKs only — **no FK to `dbo.Runs`**. Architecture test: `SecureNowCatalogDdlContractTests`.

## Remaining engineering

1. Enumerate all `REFERENCES dbo.Runs` (and other authority-band tables) in unified `ArchLucid.sql` for `securenow-operator` band candidates.
2. For each: choose integration-event or logical-key replacement before removing rows from unified catalog.
3. Disposable-SQL proof: two journals, zero cross-DB FK, tenant isolation preserved (ADR 0037).