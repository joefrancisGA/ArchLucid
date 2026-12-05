# Migration 443/447 journal reconcile (GitHub #9020)

## Symptom

Two forward DbUp scripts shared numeric prefix **443**, which made lexical ordering between them undefined and caused `scripts/ci/check_migration_numbering.py` to fail:

| Former resource | Git blob (immutable) | Introduced |
| --- | --- | --- |
| `443_HistoricalImpactIndex.sql` | `3f18b064b4a77570e82de098602e597263afae3a` | 9c35a56 |
| `443_AuthorityFindingsReviewDrafts.sql` | `1fda571c08d4ad9e148296b78e170e5aa8672463` | 4e72cf5 |

These are different migrations: FND-107 historical impact indexing versus Authority pre-seal review drafts. They must keep distinct DbUp journal identities wherever they were applied.

## Engineering resolution (merged)

[#9059](https://github.com/joefrancisGA/ArchLucid/pull/9059) ported the RC52 rename without changing DDL:

- **Review drafts** remain `443_AuthorityFindingsReviewDrafts.sql` (`1fda571c…`).
- **Historical impact** is `447_HistoricalImpactIndex.sql` (`3f18b064…`, same payload as the former `443_HistoricalImpactIndex.sql`).

On current `master`, only one file uses prefix **443**. The migration-numbering guard and its three focused tests pass. Rollback companions: `Rollback/R443_AuthorityFindingsReviewDrafts.sql`, `Rollback/R447_HistoricalImpactIndex.sql`.

Catalogs that already journaled `443_HistoricalImpactIndex.sql` keep that row; DbUp applies `447_HistoricalImpactIndex.sql` once because the resource name changed. Idempotent DDL tolerates repeat application. Disposable upgrade evidence is linked from [FND-107 verified engineering closeout](FND107_HISTORICAL_IMPACT_INDEX.md#verified-engineering-closeout).

## What remains owner-side (#9020 stays open until done)

Branch inclusion and GitHub deployment records do **not** prove which embedded resource names landed in a routed tenant catalog. Before rollout, run the [read-only journal summary](../../scripts/ops/read-historical-impact-migration-journal.sql) on each **authorized** tenant catalog and retain restricted evidence. Track that work under **G-OPS-17** in [`GTM_BACKLOG.md`](../go-to-market/GTM_BACKLOG.md).

| `ObservedShape` | Meaning for rollout planning |
| --- | --- |
| `visible-current-447-only` | Expected greenfield or catalogs that never saw the misnumbered index name. |
| `visible-legacy-443-only` | Legacy index journal only; expect a single new `447` application. |
| `visible-legacy-443-and-current-447` | Both journal names; preserve the legacy row and verify no duplicate destructive DDL. |
| `unknown-*` | Do not infer absence; obtain readable metadata before rollout. |

Do not rewrite `dbo.SchemaVersions` or rename journal rows without an explicitly governed compatibility decision.

## RC lineage (read-only)

| RC / ref | `443_HistoricalImpactIndex` | `447_HistoricalImpactIndex` | `443_AuthorityFindingsReviewDrafts` |
| --- | --- | --- | --- |
| RC49 | absent | absent | absent |
| RC50–RC51 | present (collision) | absent | present |
| RC52+ / `master` | absent | present | present |