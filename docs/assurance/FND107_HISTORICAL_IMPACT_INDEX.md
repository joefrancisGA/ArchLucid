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
