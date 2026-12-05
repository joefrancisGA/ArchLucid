> **Scope:** Internal defect investigation against retained analysis. Exposure does not establish an incorrect conclusion or authorize replay.

# FND-107 historical impact index

The routed tenant catalog holds one derived projection per retained Authority review or SecureNow analysis snapshot. The scope key is always tenant, workspace and project. Reverse component keys select candidate sources and the exact version, digest and dependency graph determine which stage outputs, findings, assessments and negative conclusions are affected. Given both version and digest constraints, both must match. Shared identities are queried across all sources in the project. Paths copied across snapshots inherit the prior algorithm pin only when the original receipt can be verified.

| Result | Meaning |
| --- | --- |
| Confirmed exposure | An exact verified pin matches the defect directly or through a verified dependency chain. |
| Potentially affected | The identity matches, but a version, digest, or dependency needed to confirm exposure is unverified. |
| Unknown lineage | The retained source has no projection, required links or evidence are missing, or the graph is cyclic. Unknown history widens investigation without implying invalidity. |
| Demonstrably unaffected | The relevant retained lineage is complete and no compatible affected pin exists. This does not apply to unindexed records, unsupported dependencies or other defects. |

## Capture and provenance

- Authority binds the sealed manifest and retained snapshot references to the exact committed run. A successful stage checkpoint must name the bound output. For FND-083 graph recovery, named local inputs also require an append-only checkpoint event matching output, input digest, topology and parent fences. The manifest's ruleset applies to publication and the assessment, not upstream findings. An empty result is indexed as a negative conclusion only if FND-077 confirms absence in the evaluated findings scope.
- SecureNow binds the successful scoped admission, checkpoint, inventory digest and retained path witness. Only the receipt-covered path families participate. An empty, verified set is a negative conclusion about those families at capture time, not a clean security report. Composite fingerprints do not prove the identity of every package, policy or individual algorithm.
- Published review and durable SecureNow completion hooks are bounded and best effort. A failed projection does not change publication or recovery. Legacy evidence is not recreated from current settings, replay inputs, inferred versions or an uncommitted descriptor. No output, source record or raw settings are written.

## Rollout and operation

Apply tenant migration 447 before deploying the SQL-backed workers. Retained sources without projections are still included in scoped queries as unknown. Trusted in-process callers can use `HistoricalImpactCapture.BackfillAsync` after establishing the existing authorized project scope. Process pages using the returned source cursor and retain the completed, unavailable and conflict counts. Writes are idempotent for identical content. Conflicting evidence is not overwritten. Re-run the backfill after transient capture failures. No public endpoint or new permission is introduced.

`HistoricalImpactQuery.InvestigateAsync` defaults to matched identities and incomplete or unindexed sources. Use `includeAll: true` to include other complete projections for comparison. Follow the cursor within the same product, scope and signature. This is not a point-in-time export. Start from the first page again to include sources added during investigation. Oversized or unverified projections remain unknown. Deleting the source removes its projection and reverse keys. Rollback drops only this rebuildable index.

FND-108 owns revalidation authorization and campaign execution.

### Compare deployed DbUp journal identities before rollout

Run the following read-only check against each authorized **routed tenant catalog** for the selected release, using an identity that can read the migration journal and see the two table definitions. Record the candidate build, catalog alias, run time, and the returned rows in restricted rollout evidence. Do not use a system-plane catalog or post tenant names or connection strings in a public issue.

```sql
SELECT DB_NAME() AS CatalogName, SYSUTCDATETIME() AS CheckedUtc,
       OBJECT_ID(N'dbo.SchemaVersions', N'U') AS JournalObjectId,
       OBJECT_ID(N'dbo.HistoricalImpactSources', N'U') AS SourcesObjectId,
       OBJECT_ID(N'dbo.HistoricalImpactComponents', N'U') AS ComponentsObjectId;

IF OBJECT_ID(N'dbo.SchemaVersions', N'U') IS NOT NULL
BEGIN
    SELECT ScriptName, Applied
    FROM dbo.SchemaVersions
    WHERE ScriptName IN (N'443_HistoricalImpactIndex.sql',
                         N'447_HistoricalImpactIndex.sql',
                         N'443_AuthorityFindingsReviewDrafts.sql')
       OR RIGHT(ScriptName, LEN(N'.443_HistoricalImpactIndex.sql')) = N'.443_HistoricalImpactIndex.sql'
       OR RIGHT(ScriptName, LEN(N'.447_HistoricalImpactIndex.sql')) = N'.447_HistoricalImpactIndex.sql'
       OR RIGHT(ScriptName, LEN(N'.443_AuthorityFindingsReviewDrafts.sql')) = N'.443_AuthorityFindingsReviewDrafts.sql'
    ORDER BY Applied, ScriptName;
END;
```

For a repeatable preflight, run the [read-only summary script](../../scripts/ops/read-historical-impact-migration-journal.sql)
in that same authorized catalog. Record only an approved catalog alias and the returned counts and shape in any
shared evidence. A missing object may mean missing metadata visibility. Confirm visibility separately before
interpreting `no-visible-index-evidence` as a clean baseline. Neither a recognized shape nor a successful
query authorizes rollout.

A journal entry for the review-drafts migration is independent of the Historical Impact migration. Keep these cases distinct:

| Journal and objects | Rollout evidence required |
| --- | --- |
| Neither historical-index filename nor any of the tables are recorded | Compare with a fresh upgrade of the matching baseline, then verify the 447 entry and both tables. |
| Old 443 index name or both old and new names recorded | Preserve the old journal and existing index rows. Match the disposable legacy-443 rehearsal, including retained rows, exactly one new 447 journal entry and a no-op repeat. |
| Only the 447 index name and both tables recorded | Verify the same resource is skipped on repeat and the index remains readable. |
| Journal inaccessible, inconsistent rows or missing table visibility | Treat the result as unknown. Obtain authorized catalog evidence and reconcile the discrepancy before rollout. |

This query does not repair the journal or run any migration. The source port is [#9059](https://github.com/joefrancisGA/ArchLucid/pull/9059). The [disposable rehearsal](https://github.com/joefrancisGA/ArchLucid/actions/runs/47142636853) is not evidence of any deployed journal. Deployed catalog evidence is tracked under **G-OPS-17** and [#9020](https://github.com/joefrancisGA/ArchLucid/issues/9020); see [migration 443/447 reconcile](MIGRATION_443_447_JOURNAL_RECONCILE.md).

## Verified engineering closeout

[#8440](https://github.com/joefrancisGA/ArchLucid/pull/8440) delivered the scoped historical-impact index, [#8531](https://github.com/joefrancisGA/ArchLucid/pull/8531) restored the verified SecureNow report-receipt reader, and [#9059](https://github.com/joefrancisGA/ArchLucid/pull/9059) carried over the RC52 migration-number correction without changing DDL.

- [Disposable SQL evidence](https://github.com/joefrancisGA/ArchLucid/actions/runs/47142636853/artifacts/15747203916) contains two passing cases with zero skips. The store test verified concurrent idempotent writes, conflicting-write rejection, keyset pagination, project isolation, tampered or unindexed records remaining unknown, and source-deletion cleanup. The upgrade test exercised DbUp against an isolated legacy-443 journal shape. It preserved the old journal entry and existing index rows, recorded migration 447 once, and tolerated a repeat.
- [Projection and receipt evidence](https://github.com/joefrancisGA/ArchLucid/actions/runs/47142636853/artifacts/15746684755) contains 30 passing Application and eight passing Core cases with zero skips. It covers the Authority and SecureNow projections, the query and reverse index, and verified receipt handling.
- Both retained TRX archives identify the same [proof checkout](https://github.com/joefrancisGA/ArchLucid/commit/4e05433cbece0c98a67858e7adade0f8751c7b29). The production and migration inputs used by the proof are retained at [pinned master](https://github.com/joefrancisGA/ArchLucid/commit/619543b7d0ca0b84eac932d3b8a67a62d8b51909). No new test run was dispatched for the closeout.

This closes the delivered scoped lookup and retained-evidence classification. It is not evidence of a deployed tenant journal, authorization for historical backfill, or evidence of a revalidation campaign. Deployed journal reconcile ([#9020](https://github.com/joefrancisGA/ArchLucid/issues/9020), **G-OPS-17**) and FND-108 remain separate.
