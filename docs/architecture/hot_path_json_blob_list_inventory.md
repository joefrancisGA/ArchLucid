# Hot-path JSON blob list inventory (TB-929 / TB-931)

**Backlog:** TB-929 (Done 2026-07-23); TB-931 (Done 2026-08-05)  
**Rule:** list/summary queries omit fat `*Json` columns by default; detail/export/forensics opt in explicitly.

## Slim by default (verified)

| Surface | Repository / shape | Omitted blob | Notes |
| --- | --- | --- | --- |
| Run dashboard lists | `HotPathRelationalQueryShapes` + `RunListSql` | `EngineProvenanceJson` | TB-585 |
| Audit timeline / search | `AuditEventListSql` + `HotPathRelationalQueryShapes` | `DataJson` unless `IncludeDataJson` | TB-577 |
| Finding keyset list | `FindingRecordListSql` + `ListFindingRecordsKeysetAsync` | `PayloadJson` | metadata columns only (title/severity already columnar) |
| Trace operator list | `AgentExecutionTraceListSql` + `GetPagedSummariesByRunIdAsync` | full `TraceJson` to app | typed dual-write columns only (TB-931); covering index `IX_AgentExecutionTraces_RunId_CreatedUtc_Summary` |
| Trace count | `CountByRunIdAsync` | `TraceJson` | trust card / totals |
| LLM cost rollup | `AgentExecutionTraceLlmCostProjectionSql` | full `TraceJson` deserialize | typed token columns only (TB-931) |
| Weekly critical findings sample | `DapperWeeklyArchitectureCriticalFindingSummaryRepository` | `PayloadJson` | title/category only |
| Evidence proposals list | `AgentResultListSql.ListEvidenceProposalsSelectColumns` | `ResultJson` | needs `ProposedEvidenceJson` by purpose |
| Rollup/compare agent results | `AgentResultListSql.GetByRunIdSelectRollupProjection` + `GetRollupProjectionByRunIdAsync` | bare full `ResultJson` | TB-2053 — JSON subpaths for claims/findings/controls only |
| Comparison history / search | `ComparisonRecordListSql` + `ComparisonRecordRepository` list methods | `PayloadJson` | TB-2057 — detail via `GetByIdAsync` only |
| Authority run detail (operator enrich) | `IRunDetailQueryService.GetRunDetailForOperatorEnrichAsync` | bare full `ResultJson` | TB-2119 — rollup projection + mute/trust; full LOB via `GetRunDetailAsync` / architecture review route |
| Authority run detail (default) | `IAuthorityQueryService.GetRunDetailAsync` | artifact LOB bodies | TB-2059 — metadata-only bundle; bodies via `IArtifactQueryService` or `loadArtifactBodies: true` |

## Intentional full-blob readers (documented)

| Surface | Method | Blob | Why |
| --- | --- | --- | --- |
| Run detail by id | `SqlRunRepository.GetByIdAsync` | `EngineProvenanceJson` | single-row detail (not a list) |
| Agent results by run | `AgentResultRepository.GetByRunIdAsync` | `ResultJson` | commit/detail/forensics — operator enrich uses TB-2119 rollup projection; buyer-summary uses TB-930 markers |
| Trace forensics | `GetPagedByRunIdAsync` | `TraceJson` | internal operator forensics endpoint |
| Trace by id / task / full run | `GetByTraceIdAsync`, `GetByTaskIdAsync`, `GetByRunIdAsync` | `TraceJson` | forensic / orchestration detail |
| Finding inspect | `DapperFindingInspectReadRepository` | `PayloadJson` | single-finding inspect |
| Comparison record by id | `ComparisonRecordRepository.GetByIdAsync` | `PayloadJson` | single-row detail (not a list) |
| Authority run detail (opt-in bodies) | `IAuthorityQueryService.GetRunDetailAsync(loadArtifactBodies: true)` | artifact LOB bodies | explicit when inline artifact content required |
| Findings snapshot load | `SqlFindingsSnapshotRepository.GetByIdAsync` / relational read | `FindingsJson` / `PayloadJson` | detail/export |
| Audit export | `AuditEventsFilteredSelectFromWhereScopeWithDataJsonNoLock` | includes `DataJson` | explicit export flag |

## Residual JSON-only / RMW notes (TB-931)

- **Authority for nested forensics:** full `TraceJson` remains the source for prompts, response text, citations, and other nested fields not dual-written.
- **Quality patches:** `PatchQualityWarningAsync` / `PatchQualityRejectedAsync` still RMW `TraceJson` for forensics consistency and dual-write `QualityWarning` / `QualityRejected` columns. Cost/list paths do **not** use that RMW.
- **Finding `PayloadJson`:** list already uses columnar title/severity; no additional typed-column migration in this ship.
- **Pre-dual-write rows:** list/cost SQL now read typed columns only; rows written before migration 294 / dual-write may show null token/cost/alias until backfilled or re-recorded.

## Drift guards

- `ArchLucid.Persistence.Tests/Sql/HotPathRelationalQueryShapeTests.cs` — run/audit/trace/finding/agent-result/comparison list constants (typed-column preference + no bare `TraceJson`)
- `AgentExecutionTraceRepositoryContractTests.GetPagedSummariesByRunIdAsync_returns_summary_slice_and_total`

## Measurement note

Qualitative expectation: operator trace list and trust-card count avoid shipping/deserializing full `TraceJson` per row into the app; cost rollups prefer typed token columns. Before/after SQL duration + response payload size should be captured on the next staging load test (not in scope for this pass).

For a smaller first measurement, run the [input-token projection benchmark](../../scripts/assurance/benchmark_trace_input_token_scalar.sql)
on a disposable SQL Server connection. It compares the old `JSON_VALUE` projection with the already-shipped
`InputTokenCount` column on the same 2,500 synthetic rows, including absent and nonnumeric values.
It checks equal row values before measuring and warms both paths before four alternating pairs. Capture each
projection's logical reads (including LOB reads), execution CPU, and elapsed time from the SQL messages.
Report the per-pair values and median, along with the engine version and compatibility level. The temporary
table and small synthetic covering index isolate the projection tradeoff. They are not a production plan,
workload baseline, or evidence for an additional schema change.

**Disposable SQL replay (2026-12-04).** SQL Server 2022 Developer CU20 (`16.0.4205.1`), Linux,
current database context compatibility level 160 (`tempdb` for this replay), `MAXDOP 1`. Both projections matched 2,500 rows and summed
to 2,303,000 tokens. Values below exclude parse and compile time.

| Pair | JSON logical / LOB reads | JSON CPU / elapsed (ms) | Typed logical / LOB reads | Typed CPU / elapsed (ms) |
| --- | ---: | ---: | ---: | ---: |
| 1 | 2,515 / 0 | 188 / 189 | 9 / 0 | 0 / 0 |
| 2 | 2,515 / 0 | 171 / 172 | 9 / 0 | 0 / 0 |
| 3 | 2,515 / 0 | 180 / 176 | 9 / 0 | 0 / 0 |
| 4 | 2,515 / 0 | 171 / 172 | 9 / 0 | 0 / 0 |
| Median | 2,515 / 0 | 175.5 / 174 | 9 / 0 | 0 / 0 |

Zero milliseconds means below the engine's reported timing resolution. This comparison supports
keeping the existing typed projection and covering index. It does not motivate another migration
or quantify the expected change on staging or production data.

## Files changed (TB-929 / TB-931)

- `ArchLucid.Persistence/Migrations/294_AgentExecutionTraces_HotScalarColumns.sql` + `ArchLucid.sql` brownfield ALTERs
- `ArchLucid.Persistence/Migrations/301_AgentExecutionTraces_RunId_CreatedUtc_SummaryCoveringIndex.sql` + `ArchLucid.sql` / unified schema parity
- `AgentExecutionTraceListSql.cs` / `AgentExecutionTraceLlmCostProjectionSql.cs` (typed columns only; no `JSON_VALUE`)
- `AgentExecutionTraceRepository.cs` (Create dual-write; quality column dual-write; read-replica routing)
- `HotPathRelationalQueryShapeTests` + inventory
