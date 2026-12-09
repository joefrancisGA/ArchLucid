> **Scope:** Contributor-reference — SQL scripts — reference & operations - full detail, tables, and links in the sections below.

> **Spine doc:** [`START_HERE.md`](../START_HERE.md).


# SQL scripts — reference & operations

This document is the **canonical guide** to every SQL artifact in ArchLucid: what each file does, how it is executed, how the pieces relate, and how to change schema safely.

**Related:** [DATA_MODEL.md](DATA_MODEL.md) (tables and domains at a glance) · [README.md](../REPOSITORY_README.md) (database setup & DbUp) · [TEST_STRUCTURE.md](TEST_STRUCTURE.md) (`DatabaseMigrationScriptTests`)

---

## 1. Why there are two SQL pathways

ArchLucid uses **two** mechanisms for SQL Server schema (by design):

| Pathway | When it runs | Engine | Script source | Purpose |
|--------|----------------|--------|----------------|--------|
| **DbUp migrations** | API startup when **`ConnectionStrings:ArchLucid`** is set (single-catalog) **or split startup** when **`ArchLucid:SqlTopology:Mode=SystemWithPerTenantCatalogs`** | SQL Server | `ArchLucid.Persistence/Migrations/*.sql` (+ optional **`Migrations/Baseline/`**) embedded in **ArchLucid.Persistence** **and** control-plane scripts under **`Migrations/System/`** | **Authoritative upgrades** for deployed and test databases; ordered, transactional, logged. **System plane** scripts apply only to the control catalog via `DatabaseMigrator.RunSystem` / full `Run` on shared hosts. **Tenant plane** scripts apply to product catalogs via `DatabaseMigrator.RunTenant`. |
| **Persistence schema bootstrap** | First use of Dapper SQL persistence (same DB as API typically) | SQL Server | `ArchLucid.Persistence/Scripts/ArchLucid.sql` copied to **ArchLucid.Persistence** output as `Scripts/ArchLucid.sql` | Ensures **authority + decisioning** objects exist; runs **full** consolidated DDL in `GO` batches (see §3). |

**Important:**

- **`appsettings.Advanced.json`** (optional, loaded in **`ArchLucid.Api/Program`**) is chained **after** the default configuration providers, so it can override earlier environment variables (for example **`ArchLucid:Persistence:AllowRlsBypass=false`** while **`SqlServer:RowLevelSecurity:ApplySessionContext`** is **true**). The API then re-applies **`AddEnvironmentVariables()`** so **`ARCHLUCID_ALLOW_RLS_BYPASS`** and **`ArchLucid__Persistence__AllowRlsBypass`** from CI or hosts still enable coordinated RLS break-glass for **`SqlRowLevelSecurityBypassAmbient.Enter()`** during schema bootstrap.
- **API / Worker startup (`ArchLucidPersistenceStartup`):** runs **DbUp first**, then **`SqlSchemaBootstrapper`** (`ArchLucid.sql`). If bootstrap ran first on an **empty** catalog, `ArchLucid.sql` would create objects that migration **`001`** also creates; DbUp would then see an empty **`SchemaVersions`** journal and fail with **“There is already an object named …”**. DbUp-first matches **`DatabaseMigrator.Run`**-only integration setups (e.g. **`ARCHLUCID_SQL_TEST`** full regression).
- **Production / dev SQL Server:** Schema evolution is driven by **migrations**. The consolidated `ArchLucid.sql` is still run after DbUp and should stay **aligned** with migrations + authority DDL, but **do not** rely on it alone for long-lived DB upgrades.
- **Integration tests:** `WebApplicationFactory` hosts use **SQL Server** (e.g. `localhost` with a per-run database name from **`ArchLucidApiFactory`**). **DbUp** runs on test host startup against that database, same as production code paths.

---

## 2. File locations (quick inventory)

| Path | Role |
|------|------|
| `ArchLucid.Persistence/Scripts/ArchLucid.sql` | SQL Server **consolidated** schema (tenant / product plane). Source of truth for **greenfield** / manual runs / Persistence bootstrap copy. |
| `ArchLucid.Persistence/Scripts/ArchLucid.System.sql` | SQL Server **consolidated** schema (**system / control-plane** catalog only). Runs after `DatabaseMigrator.RunSystem` via `SqlSchemaBootstrapper`; keep aligned with `Migrations/System/*.sql`. |
| `ArchLucid.Persistence/Scripts/ArchLucid.Master.sql` | SQL Server **master** catalog DDL (development-only `dbo.usp_ArchLucid_ResetDevelopmentCatalog`). Copied to build output; deployed by the Development host; not applied by DbUp. |
| `ArchLucid.Persistence/Scripts/ArchLucid_Unified_Schema.sql` | IaC reference subset generated from `ArchLucid.sql`. Regenerate: `python scripts/ci/build_archlucid_unified_schema_sql.py` or `bash scripts/ci/update_archlucid_unified_schema_snapshot.sh`. CI: `scripts/ci/check_archlucid_unified_schema_snapshot.sh` (**TB-066**). |
| `ArchLucid.Persistence/Scripts/README.md` | Short pointer to this doc for repo browsers. |
| `ArchLucid.Persistence/Migrations/001_*.sql` … `022_*.sql` | Incremental **DbUp** scripts (SQL Server); see §4 catalog. |
| `ArchLucid.Persistence/Migrations/README.md` | Short pointer + naming rule for DbUp ordering. |
| `ArchLucid.Persistence` output | `Scripts/ArchLucid.sql`, `Scripts/ArchLucid.System.sql`, and `Scripts/ArchLucid.Master.sql` — MSBuild copies (`CopyToOutputDirectory`). |

**Schema drift verification (TB-065):** after DbUp, `ArchLucid.Persistence.MigrateVerify` compares live catalog metadata to curated sentinel manifests (`TenantSchemaSentinelManifest`, `SystemSchemaSentinelManifest`). Failures name missing tables, columns, or indexes. Optional flags: `--skip-drift`, `--system-plane`.

**Rolling deploy lint (TB-068):** `scripts/ci/check_migration_rolling_deploy_patterns.py` — see [runbooks/MIGRATION_ROLLBACK.md](../runbooks/MIGRATION_ROLLBACK.md#rolling-deploy-migrations).

There is **no** remaining `001_AuthorityStore.sql` under Persistence; authority DDL lives inside `ArchLucid.sql`.

### 2.1 Development catalog reset (`ArchLucid.Master.sql`)

Local **Reset Database** (dev testing panel) drops and recreates the SQL catalog, then replays DbUp + `ArchLucid.sql` bootstrap + optional demo seed. That work is allowed **10 minutes** (`SqlCommandTimeouts.ExtendedSeconds`, UI proxy `PROXY_UPSTREAM_CATALOG_RESET_FETCH_TIMEOUT_MS`).

The drop/create SQL lives in **`master`** because you cannot `DROP DATABASE` the catalog you are connected to:

```sql
-- SSMS: connect to master. Set execution timeout to 0 or >= 600 seconds.
EXEC dbo.usp_ArchLucid_ResetDevelopmentCatalog
    @DatabaseName = N'ArchLucid',
    @Confirm = N'RESET';
```

Then restart the ArchLucid API so migrations, schema bootstrap, default scope rows, and demo seed replay. The UI button runs the same procedure and continues those steps in-process (no restart). The Development host deploys the procedure onto `master` at startup (best-effort) and again at the start of each reset.

---

## 3. `ArchLucid.sql` (SQL Server consolidated)

### 3.1 Purpose

- **Single readable file** describing the **entire** SQL Server surface area used by ArchLucid today: legacy API/agent/commit tables, export/comparison/decision nodes, and the **authority** (`Runs` with `UNIQUEIDENTIFIER`), **Dapper** repositories, and **decisioning** (recommendations, advisory, digests, alerts, composite rules, policy packs).
- **Idempotent** for objects it creates: safe to run multiple times on a database where objects may already exist from DbUp or an older run.

### 3.2 How it is executed

- **`SqlSchemaBootstrapper`** (`ArchLucid.Persistence`) reads the file as text, splits on **`GO`** (line-based, case-insensitive), and executes each batch with Dapper against the **application** SQL connection (from `ISqlConnectionFactory`).
- Path resolution: `Path.Combine(assemblyDir, "Scripts", "ArchLucid.sql")` where the assembly is **ArchLucid.Persistence** (see `ArchLucidStorageServiceCollectionExtensions`).
- **Requirement:** `ArchLucid.sql` must use **`GO`** batch separators compatible with that splitter (batch per logical unit).

### 3.3 Idempotency rules (what “safe to re-run” means)

| Pattern | Meaning |
|---------|--------|
| `IF OBJECT_ID(N'dbo.Table', N'U') IS NULL` + `CREATE TABLE` | Table created only if missing. |
| Inline **`INDEX … NONCLUSTERED`** inside `CREATE TABLE` | Indexes are created **with** the table on first creation only. If the table already exists without them, **this script does not add missing indexes** (same limitation as before when indexes were separate statements inside the same `IF` block). |
| `IF NOT EXISTS (…sys.foreign_keys…)` + `ALTER TABLE … ADD CONSTRAINT … FOREIGN KEY` | Repairs **missing FKs** on **existing** tables (legacy or partial restores). |
| No `COL_LENGTH` / `ALTER ADD` for normal columns in consolidated script | **Column** changes for existing deployments belong in **DbUp migrations**; consolidated file assumes **greenfield `CREATE TABLE`** or migrations already applied. |

### 3.4 Document structure (sections)

Read the file top-down; major comment banners include:

1. **`/* ---- Core ---- */`** — `ArchitectureRequests` (requests are still keyed here; run header is **`dbo.Runs`**).
2. **`/* ---- Agents ---- */`** — `AgentTasks`, `AgentResults`, FK batches.
3. **`/* ---- Manifest / evidence ---- */`** — `EvidenceBundles`, `AgentEvidencePackages`, `AgentExecutionTraces`. (**`dbo.GoldenManifestVersions`** was removed in ADR 0030 PR A4 / migration `111_DropGoldenManifestVersions_Legacy.sql`; coordinator-shaped manifests persist under **`dbo.GoldenManifests`** on the Authority path. **`dbo.DecisionTraces`** and unwired Confluence publish tables were removed in migration **`296_DropUnusedCoordinatorAndConfluenceTables.sql`**; authority rule audits persist under **`dbo.DecisioningTraces`**.)
4. **`/* ---- RunExportRecords ---- */`** — Export records linked by string `RunId` (correlates with **`dbo.Runs.RunId`** as **N** hex).
5. **`/* ---- ComparisonRecords ---- */`** — Comparisons, replay payloads, label/tags, FKs.
6. **`/* ---- Decision Engine v2 ---- */`** — `DecisionNodes`, `AgentEvaluations`.
7. **`/* ---- Authority / Dapper … */`** — **`dbo.Runs`** (`UNIQUEIDENTIFIER` **RunId** — sole persisted run header), snapshots, manifests, bundles, audit, provenance, conversations, then decisioning tables (`RecommendationRecords`, advisory, digests, alerts, policy packs, etc.).

### 3.5 Run identity (post–049)

| Layer | `RunId` shape | Notes |
|-------|----------------|------|
| **`dbo.Runs.RunId`** | `UNIQUEIDENTIFIER` | Authority header; lifecycle strings may appear on **`LegacyRunStatus`**. |
| Coordinator tables (`AgentTasks`, …) | `NVARCHAR(64)` | Logical correlation key — same value as **`dbo.Runs.RunId`** formatted **`N`** (no dashes). **No FK** to a second run table after **047**/**049**. (**`GoldenManifestVersions`** retired — see migration **111**.) |

### 3.6 Indexes

- All **nonclustered** secondary indexes are declared **inline** on `CREATE TABLE` using SQL Server syntax:  
  `INDEX IX_Name NONCLUSTERED (col1, col2 DESC) [WHERE (…)]`  
- **Filtered** indexes match prior behavior (e.g. nullable snapshot id columns, `ComparisonRecords.Label`).

### 3.7 When to change `ArchLucid.sql`

- **Always** when you add or change objects that Persistence bootstrap must create on a **fresh** database.
- **Always** add or extend a **DbUp migration** for SQL Server deployments that already exist.

### 3.8 `ArchLucid.System.sql` (system / control-plane catalog)

Used when **`ArchLucid:SqlTopology:Mode=SystemWithPerTenantCatalogs`**. The system catalog holds tenant directory rows, database bindings, and warm-catalog standby — not product review data.

| Aspect | Detail |
|--------|--------|
| **Execution** | After **`DatabaseMigrator.RunSystem`**, **`ArchLucidPersistenceStartup`** runs **`SqlSchemaBootstrapper`** against **`Scripts/ArchLucid.System.sql`** (same **`GO`** batch splitter as tenant bootstrap). |
| **Idempotency** | Same patterns as §3.3: `IF OBJECT_ID … IS NULL` + inline indexes; check constraints added with `IF NOT EXISTS` on `sys.check_constraints`. |
| **Brownfield** | Forward changes ship under **`Migrations/System/NNN_*.sql`**; keep consolidated DDL aligned (CI: **`assert_forward_migration_touches_archlucid_system_sql.py`**). |
| **Tables** | `dbo.Tenants`, `dbo.TenantDatabaseBindings`, `dbo.WarmTenantCatalogStandby` (see §4.4). **`dbo.TenantDatabaseProvisioningJobs`** dropped in **System/004** (unused). |

---

## 4. DbUp migrations (`ArchLucid.Persistence/Migrations/`)

### 4.0 Greenfield baseline (`Migrations/Baseline/`)

- **`Migrations/Baseline/000_Baseline_2026_04_17.sql`** is a **single forward script** that replays the cumulative effect of migrations **`001`–`050`** (mechanical union of those files; regenerate if that band changes).
- **`GreenfieldBaselineMigrationRunner`** (called from **`DatabaseMigrator.Run`** before DbUp) runs whenever **`dbo.SchemaVersions`** does **not** yet record **`001_InitialSchema`** — including a **non-empty** journal missing that row (shared CI drift). It **replays embedded migrations `001`–`050` in order** (same batches as DbUp would) when tenant tables are absent, then **stamps** those script names into **`SchemaVersions`** so DbUp continues at **`051`** onward. If **`ArchitectureRequests`** already exists but **`dbo.AuditEvents`** does not (empty or inconsistent journal, partial CI catalog), it **stamps** after **replaying through `050`** when **`AuditEvents`** is still missing: from **`035`** when **`dbo.Runs`** already exists, or from **`017`** when **`dbo.Runs`** is missing (scripts in **`035`–`050`** assume **`dbo.Runs`** from **`017_GraphSnapshots_ParentTables`**, e.g. **`039_RowVersion`**). That avoids DbUp hitting `060`+ DDL against a missing **`AuditEvents`** table or re-executing **`001`** DDL. Tenant presence is detected with **`OBJECT_ID` on `dbo` and on `QUOTENAME(SCHEMA_NAME()) + '.ArchitectureRequests'`** (001 uses an unqualified **`CREATE TABLE`**, so the target is often the session default schema), plus **`sys.objects`** in **`SCHEMA_NAME()`** for name collisions, **and** an **`EXISTS` on `sys.tables`** for **`ArchitectureRequests`** in **any** user schema (shared CI catalogs may not use **`dbo`**). The same drift pattern applies to **`017_GovernanceWorkflow`**: governance workflow tables are detected via **`sys.tables`** across schemas so **`017_GovernanceWorkflow`** is skipped when any exist; the runner also treats that as tenant-like drift **and** skips re-executing that file during **`017`–`050`** replay (embedded names sort lexicographically so that script runs **before** **`017_GraphSnapshots_ParentTables`**). If **`001`** or **`017_GovernanceWorkflow`** replay still throws a duplicate-table **`SqlException`** (metadata edge case or race), the runner applies the same **stamp + optional `017`–`050` / `035`–`050`** repair as the tenant-present path. The checked-in **`000_Baseline_*.sql`** file is a **documentation / audit union** of those scripts (regenerate with the repo script when `001`–`050` change); runtime does **not** split that mega-file on `GO` (comment-safe).
- **Brownfield / existing databases** that already ran **`001`** keep the normal incremental path; the baseline file is **not** executed.
- Baseline scripts are **not** part of the “latest ten rollback” CI guard (only root **`NNN_*.sql`** forward files are).

#### 4.0.1 `GreenfieldBaselineMigrationRunner` decision flow (TB-069)

Use this sequence when debugging shared CI catalogs or empty journals — the runner is the repair layer **before** DbUp applies **`051+`**.

```mermaid
sequenceDiagram
    participant DM as DatabaseMigrator.Run
    participant GB as GreenfieldBaselineMigrationRunner
    participant DB as SQL catalog
    participant DU as DbUp (051+)

    DM->>GB: TryApplyBaselineAndStampThrough050
    alt SchemaVersions already has 001_InitialSchema
        GB-->>DM: no-op (brownfield incremental path)
    else Journal missing 001 or tenant tables absent
        GB->>DB: Detect ArchitectureRequests / Runs / AuditEvents
        alt Full greenfield (no tenant tables)
            GB->>DB: Replay embedded 001..050 in order
        else Tenant present but AuditEvents missing
            GB->>DB: Replay from 017 or 035..050 (sparse-stamp repair)
        else Duplicate-table SqlException on 001 or 017_GovernanceWorkflow
            GB->>DB: Stamp + optional 017..050 / 035..050 repair
        end
        GB->>DB: INSERT SchemaVersions rows through 050
    end
    DM->>DU: Continue at 051+ only
```

**Post-stamp verification:** integration tests in `GreenfieldBaselineMigrationRunnerSqlIntegrationTests`, `JournalDriftBaselineRepairSqlIntegrationTests`, and unit tests in `GreenfieldBaselineMigrationRunnerTests` / `BaselineRepairPlan` cover empty catalogs, partial journals, non-`dbo` tenant sentinels, duplicate-table catch paths, and journal repair — not a second full schema diff in production.

### 4.1 Mechanics

- Scripts are **`EmbeddedResource`** in **ArchLucid.Persistence** (`Migrations\*.sql` plus `Migrations\Baseline\*.sql` — consolidated `Scripts\ArchLucid.sql` is never picked up by DbUp).
- **DbUp** (`DatabaseMigrator.Run`) selects embedded names that contain **`.Migrations.`** and end with **`.sql`**, but **excludes** **`.Migrations.Baseline.`** (baseline is applied by **`GreenfieldBaselineMigrationRunner`**, not DbUp’s script provider).
- **Parallel `dotnet test` / shared CI catalogs:** `DatabaseMigrator.Run` (and `RunExcludingTrailingScripts`) take a **process-wide mutex** keyed from the connection string so two hosts do not interleave **`GreenfieldBaselineMigrationRunner`** + DbUp on the same catalog (a common source of duplicate **`FK_FindingsSnapshots_*`** errors). **`IsKnownDuplicateBaselineConstraintName`** also recognizes those FK names for catch-and-stamp repair when journal drift still slips through.
- Ordering is **lexicographic by embedded resource name** — keep the filename prefix pattern **`001_`**, **`002_`**, … (see `DatabaseMigrationScriptTests`).

### 4.2 Catalog (one file = one version step)

| File | Summary |
|------|--------|
| **001_InitialSchema.sql** | Base API schema: requests, runs, agents, manifests, evidence, decision traces, export records, core indexes/FKs. |
| **002_ComparisonRecords.sql** | `ComparisonRecords` table for stored comparisons / replay payloads. |
| **003_ComparisonRecords_LabelAndTags.sql** | Adds `Label`, `Tags` on `ComparisonRecords`. |
| **004_DecisionNodes_And_Evaluations.sql** | `DecisionNodes`, `AgentEvaluations`. |
| **005–007** | `ArchitectureRuns` snapshot id columns (`ContextSnapshotId`, `GraphSnapshotId`, `ArtifactBundleId`). |
| **008–016** | Recommendations, advisory, digests, alerts, routing, composite rules, policy packs, scoped assignments. |
| **017_GraphSnapshots_ParentTables.sql** | Authority **`Runs`**, **`ContextSnapshots`**, **`GraphSnapshots`** (parent of **`GraphSnapshotEdges`** FK). |
| **018_GraphSnapshotEdges.sql** | Denormalized graph edges table + index. |
| **019_RetrievalIndexingOutbox.sql** | Post-commit retrieval indexing outbox. |
| **020_PerformanceIndexes_HotLists.sql** | Hot-list indexes (e.g. scoped **`Runs`** lists). |
| **021_ArchitectureRunIdempotency.sql** | **`ArchitectureRunIdempotency`** for **`Idempotency-Key`** on create run. |
| **022_GraphSnapshotEdges_IndexKeyLength.sql** | Index shape fix for **`GraphSnapshotEdges`** (1700-byte key limit). |
| **023–030** | Relational snapshot children, performance indexes, idempotency, retrieval outbox, governance workflow extras, archival flags, RLS pilot on **`dbo.Runs`** (superseded by 036), etc. |
| **031_ProductLearningPilotSignals.sql** | **58R:** Scoped pilot/product signals (trust / reject / revise / follow-up) with optional **`PatternKey`** for aggregation. |
| **035_AuditProvenanceConversationTables.sql** | **`AuditEvents`**, **`ProvenanceSnapshots`**, **`ConversationThreads`**, and **`HostLeaderLeases`** (host DDL merged here so **`035_*`** stays unique under DbUp lexical ordering). |
| **036_RlsArchiforgeTenantScope.sql** | (removed: ADR 0037) RLS machinery removed; scope-triple columns and app-layer predicates are the isolation control per ADR 0037. |
| **038_GovernanceWorkflow.sql** | Governance approval / promotion / environment activation tables (renumbered from 017 to avoid duplicate **`017_*`** prefix with graph parents). |
| **032_ProductLearningPlanningBridge.sql** | **59R:** Improvement themes, bounded plans (`BoundedActionsJson`), links to **`ArchitectureRuns`**, **`ProductLearningPilotSignals`**, and authority bundle artifacts / pilot hints. |
| **047_DropForeignKeysToArchitectureRuns.sql** | Drops **15** FK constraints from coordinator / learning tables to **`dbo.ArchitectureRuns`** (see migration header for names). Does **not** add FKs to **`dbo.Runs`** (**`UNIQUEIDENTIFIER`** vs legacy **`NVARCHAR(64)`** **`RunId`**). |
| **049_DropArchitectureRunsTable.sql** | **`DROP TABLE dbo.ArchitectureRuns`** when present (after **047**). Greenfield **`ArchLucid.sql`** no longer creates **`ArchitectureRuns`**. |
| **111_DropGoldenManifestVersions_Legacy.sql** | **`DROP TABLE dbo.GoldenManifestVersions`** (ADR 0030 PR A4). |
| **296_DropUnusedCoordinatorAndConfluenceTables.sql** | **`DROP TABLE`** **`dbo.ConfluencePublishJobs`**, **`dbo.ConfluencePublishingTargets`**, **`dbo.DecisionTraces`** (unused / unwired). Rollback: **`Rollback/R296_*.sql`**. |
| **050_PolicyPackChangeLog.sql** | Append-only **`dbo.PolicyPackChangeLog`** (policy pack / version / assignment mutations). |
| **051_AuditEvents_DenyUpdateDelete.sql** | When database role **`ArchLucidApp`** exists: **`DENY UPDATE`** and **`DENY DELETE`** on **`dbo.AuditEvents`** (append-only enforcement). Skips if role absent. See **`docs/AUDIT_COVERAGE_MATRIX.md`**. |
| **116_CheckJson_CorePayloadColumns.sql** | **`CHECK (ISJSON(…) = 1)`** on selected **`NVARCHAR(MAX)`** JSON contract columns when no row violates the predicate. Rollback: **`Rollback/R116_CheckJson_CorePayloadColumns.sql`**. |
| **096_RlsTenantIdOnlyTables.sql** | (removed: ADR 0037) RLS machinery removed. `dbo.SentEmails`, `dbo.TenantLifecycleTransitions`, `dbo.TenantTrialSeatOccupants` are classified `tenant-id-on-row` per `TENANT_TABLE_ISOLATION_CLASSIFICATION.md`. |
| **097_TenantOnboardingState.sql** | **`dbo.TenantOnboardingState`** (`TenantId` PK, **`FirstSessionCompletedUtc`**). Rollback: **`Rollback/R097_*.sql`**. |
| **274_Runs_PackageOrigin.sql** | **`dbo.Runs.PackageOrigin`** (`NVARCHAR(16)` NULL) — TB-740 architecture package origin badges (created vs reviewed). Mutable intake metadata; not sealed by **`TR_Runs_SealCommittedHeader`**. Rollback: **`Rollback/R274_Runs_PackageOrigin.sql`**. |
| **300_Archival_Cascade_SignedReviewRecords_ColLength.sql** | **`dbo.Archival_CascadeFromArchivedRuns`**: `COL_LENGTH` checks **`SignedReviewRecords`** (base table) or **`GoldenManifests`** so ADR 0064 synonym catalogs still cascade. Rollback: **`Rollback/R300_*.sql`**. |
| **321_Runs_GovernanceScopeJson.sql** | Adds **`GovernanceScopeJson`** and extends **`TR_Runs_SealCommittedHeader`**. Guards with **`OBJECT_ID(N'dbo.Runs', N'U')`**, which is a no-op after ADR 0064 (synonym). |
| **322_Reviews_GovernanceScopeJson_Repair.sql** | Repair: add **`GovernanceScopeJson`** on physical **`dbo.Reviews`** (fallback **`dbo.Runs`**) and recreate the seal trigger. Rollback: **`Rollback/R322_*.sql`**. |
| **323_Architectures.sql** | Creates **`dbo.Architectures`** and adds **`ArchitectureId`** on the physical run table (**`dbo.Reviews`** after ADR 0064, else **`dbo.Runs`**). Do not `ALTER TABLE dbo.Runs` — that name is a synonym after 295 (SQL 4909). Rollback: **`Rollback/R323_*.sql`**. |
| **324_ArchitectureRecurrenceAndImproveLoop.sql** | Adds **`ArchitectureId`** on **`dbo.ArchitectureReviewRecurrenceSchedules`** and **`ImproveLoopEvidenceJson`** on the physical run table (same Reviews/Runs resolution as 323). Rollback: **`Rollback/R324_*.sql`**. |
| **325_Runs_KnowledgeModelId.sql** | Adds **`KnowledgeModelId`** on the physical run table (same Reviews/Runs resolution as 323). Rollback: **`Rollback/R325_*.sql`**. |
| **335_DropUnusedFineTunedModelRegistryEntries.sql** | **`DROP TABLE dbo.FineTunedModelRegistryEntries`** (267 reserved shell; never written). **`FineTuningTrainingExportAudits`** stays. Rollback: **`Rollback/R335_*.sql`**. |
| **414_VerifiedRemediationControlAssociations.sql** | Identifier row for a verified remediation instance, its verification inventory snapshot, and a control. No payload. Rollback: **`Rollback/R414_VerifiedRemediationControlAssociations.sql`**. |
| **422_SecurityEvidencePathRoutingPrincipalWidth.sql** | Widens the SecureNow routing principal to match inventory tag values. Rollback: **`Rollback/R422_SecurityEvidencePathRoutingPrincipalWidth.sql`**. |
| **423_SecurityEvidencePathRoutingReferenceWidth.sql** | Widens the SecureNow routing source reference to preserve the full inventory resource ID. Rollback: **`Rollback/R423_SecurityEvidencePathRoutingReferenceWidth.sql`**. |
| **436_AzureDevOpsThreadCreateClaims.sql** | Adds tenant-local atomic send claims for server-side Azure DevOps PR threads. Rollback: **`Rollback/R436_AzureDevOpsThreadCreateClaims.sql`** (empty table only). |
| **437_OutboundWebhookDispatchClaims.sql** | Adds tenant-local atomic send reservations for queued webhook events. Rollback: **`Rollback/R437_OutboundWebhookDispatchClaims.sql`** (empty table only). |

**Note:** Authority-chain tables also appear in **`ArchLucid.sql`** for Persistence bootstrap parity.
| **439_AnalysisStageRecovery.sql** | Adds tenant-scoped fenced stage checkpoints and SecureNow recovery jobs. Rollback: **`Rollback/R439_AnalysisStageRecovery.sql`**. |
| **440_AnalysisStageRecoveryHistory.sql** | Adds append-only superseded stage checkpoints. Rollback: **`Rollback/R440_AnalysisStageRecoveryHistory.sql`**. |
| **441_AnalysisStageCoverageReason.sql** | Adds nullable sanitized coverage reasons to current and historical checkpoints and restricts the current value to failed stages. Rollback: **`Rollback/R441_AnalysisStageCoverageReason.sql`**. |
| **442_CoverageEngineering.sql** | Tenant-scoped coverage-engineering case tracking. Rollback: **`Rollback/R442_CoverageEngineering.sql`**. |
| **443_AuthorityFindingsReviewDrafts.sql** | Adds an append-only project-scoped draft used by the opt-in Authority pre-seal review. It does not change authoritative findings uniqueness or permit updates to sealed evidence. Rollback refuses to remove retained drafts. |
| **444_HistoricalRevalidationCampaigns.sql** | FND-108 immutable campaign plans for corrected historical revalidation. Rollback: **`Rollback/R444_HistoricalRevalidationCampaigns.sql`**. |
| **454_AssessmentCorrectionSupersessions.sql** | FND-110 append-only assessment supersession metadata. Rollback: **`Rollback/R454_AssessmentCorrectionSupersessions.sql`**. |
| **445_MarketingPricingQuoteAgingElapsedThresholds.sql** | Elapsed-hour thresholds for pricing quote SLA status (clock-hour safe). Rollback: **`Rollback/R445_MarketingPricingQuoteAgingElapsedThresholds.sql`**. |
| **446_AuditEvidenceVerificationProvenance.sql** | Optional verification provenance on newly collected audit evidence rows (no backfill). Rollback: **`Rollback/R446_AuditEvidenceVerificationProvenance.sql`**. |
| **447_HistoricalImpactIndex.sql** | FND-107 derived historical impact projection tables (`HistoricalImpactSources`, `HistoricalImpactComponents`). Renumbered from **`443_HistoricalImpactIndex.sql`** ([#9059](https://github.com/joefrancisGA/ArchLucid/pull/9059); journal reconcile [#9020](https://github.com/joefrancisGA/ArchLucid/issues/9020)). Rollback: **`Rollback/R447_HistoricalImpactIndex.sql`**. |
| **448_ApprovedArchitectureRegistryEntries.sql** | Tenant-authored approved-architecture registry (golden-path library). Rollback: **`Rollback/R448_ApprovedArchitectureRegistryEntries.sql`**. |
| **449_PostureObservationLedger.sql** | Receipt-bound SecureNow posture observations and baseline bindings. Rollback: **`Rollback/R449_PostureObservationLedger.sql`**. |
| **451_RiskExceptionConditionalApprovalRuntimeRole.sql** | Reserves the existing `ArchLucidApp` role if absent and gives it read-only access to conditional approval history even when the runtime principal is added after migrations. Forward-only permission repair. [Recovery procedure](../../ArchLucid.Persistence/Migrations/Rollback/R451_RiskExceptionConditionalApprovalRuntimeRole.sql) refuses in-place rollback and preserves the write denials. |
| **457_RiskExceptionConditionalApprovalWriterRole.sql** | FND-136 append-only writer role `ArchLucidConditionalApprovalWriter` (`GRANT SELECT, INSERT`; `DENY UPDATE, DELETE`). Used via `ConnectionStrings:ArchLucidConditionalApprovalWriter`, separate from `ArchLucidApp`. |
| **458_CloudResourceIdentities_AiWorkloadKind.sql** | FND-185 optional `AiWorkloadKind` on `dbo.CloudResourceIdentities` with classifier backfill for existing rows. |
| **459_AzureAiWorkloadIdentityBindings.sql** | FND-186 optional materialized `dbo.AzureAiWorkloadIdentityBindings` per inventory snapshot. |
| **460_AzureAiWorkloadIdentityBindings_EntraGroups.sql** | FND-186 optional `EntraDirectGroupNodeIdsJson` on materialized AI workload identity binding rows. |
| **452_RepairPostureBaselineDesignationForeignKey.sql** | Repairs the posture binding foreign key to the scoped `AzureInventoryBaselines.BaselineId`. DbUp prepends the same idempotent SQL when applying an unjournaled 449, which keeps the original 449 resource and journal name unchanged. Catalogs with 449 already journaled receive the forward repair. No binding rows are rewritten. Retiring a baseline removes only the binding. The underlying posture observation remains until its inventory snapshot is removed. [Recovery procedure](../../ArchLucid.Persistence/Migrations/Rollback/R452_RepairPostureBaselineDesignationForeignKey.sql) refuses to reinstate the unsafe legacy key. |
| **459_AzureAiWorkloadIdentityBindings.sql** | FND-186 optional materialized `dbo.AzureAiWorkloadIdentityBindings` per inventory snapshot. |

### 4.3 Adding a new migration `0NN_…`

1. Create `ArchLucid.Persistence/Migrations/0NN_YourChange.sql` (idempotent `IF` / `IF NOT EXISTS` patterns preferred).
2. Update **`ArchLucid.sql`** with the same objects/columns/indexes for greenfield parity.
3. Run tests; optionally extend **`DatabaseMigrationScriptTests`** if you add new ordering rules.
4. Update §4.2 in this file.

### 4.4 System-plane migrations (`Migrations/System/`)

Applied only to the **control catalog** via **`DatabaseMigrator.RunSystem`**. Keep **`ArchLucid.System.sql`** in parity when editing these scripts.

| Script | Purpose |
|--------|---------|
| **001_SystemTenantDirectory.sql** | **`dbo.Tenants`** directory + commercial/trial metadata and baseline check constraints. |
| **002_TenantDatabaseBindings.sql** | **`dbo.TenantDatabaseBindings`** + **`dbo.TenantDatabaseProvisioningJobs`** (jobs dropped in **004**). |
| **003_WarmTenantCatalogStandby.sql** | Warm catalog pool for signup latency (**TB-018**). |
| **004_DropUnusedTenantDatabaseProvisioningJobs.sql** | **`DROP TABLE dbo.TenantDatabaseProvisioningJobs`** (unused; provisioning uses bindings + warm standby). |
| **009_HistoricalProductDefects.sql** | FND-108 global product defects and per-product corrected replay image bindings. |

### 4.5 Adding a new system-plane migration `System/0NN_…`

1. Create `ArchLucid.Persistence/Migrations/System/0NN_YourChange.sql` (idempotent patterns preferred).
2. Update **`ArchLucid.System.sql`** with the same objects/columns/indexes for greenfield parity.
3. Extend **`SystemSchemaSentinelManifest`** when new sentinels are required for drift checks.
4. Update §4.4 in this file.

---

## 5. Change checklist (schema work)

Treat this checklist as a **definition of done** for every schema change. Do not merge without completing each applicable item.

### Required for every SQL change

- [ ] **DbUp migration:** new `ArchLucid.Persistence/Migrations/0NN_*.sql` for SQL Server incremental change. Use `IF NOT EXISTS` / `IF OBJECT_ID IS NULL` patterns; migrations must be idempotent.
- [ ] **`ArchLucid.Persistence/Scripts/ArchLucid.sql`:** same objects, columns, and indexes as the migration — keeps greenfield provisioning in parity.
- [ ] **`ArchLucid.Persistence/Scripts/ArchLucid_Unified_Schema.sql`:** regenerate when `ArchLucid.sql` changes — `python scripts/ci/build_archlucid_unified_schema_sql.py` or `bash scripts/ci/update_archlucid_unified_schema_snapshot.sh` (**TB-066**).
- [ ] **Migration catalog:** update §4.2 of this file with the new migration number and description.

### Required for every **system-plane** SQL change

- [ ] **System DbUp migration:** new `ArchLucid.Persistence/Migrations/System/0NN_*.sql` for control-catalog changes.
- [ ] **`ArchLucid.Persistence/Scripts/ArchLucid.System.sql`:** same objects, columns, and indexes as the system migration.
- [ ] **System migration catalog:** update §4.4 of this file.
- [ ] **`SystemSchemaSentinelManifest`:** extend when drift verification must cover new tables/columns/indexes.

### Required when schema changes affect data access

- [ ] **C# repositories / contracts:** update Dapper queries, `IRepository` methods, and any affected DTOs in `ArchLucid.Contracts` or `ArchLucid.Persistence.Data.*`.
- [ ] **`docs/DATA_MODEL.md`:** update the conceptual data model to reflect new or modified tables/columns.

### Required when schema changes affect seeding or demos

- [ ] **`DemoSeedService`:** if demo data references the new table or column, update `EnsureXxxAsync` to include it.
- [ ] **`DemoSeedServiceTests`:** verify the idempotency test still passes after the change.
- [ ] **`DatabaseMigrationScriptTests`:** extend if new ordering or naming rules need to be enforced.

### CI gate

Merge-blocking on PRs and pushes:

- `scripts/ci/assert_forward_migration_touches_archlucid_sql.py` — forward tenant `Migrations/NNN_*.sql` must co-touch `ArchLucid.sql`.
- `scripts/ci/assert_forward_migration_touches_archlucid_system_sql.py` — forward `Migrations/System/NNN_*.sql` must co-touch `ArchLucid.System.sql` (**TB-064**).
- `scripts/ci/check_archlucid_unified_schema_snapshot.py` — checked-in `ArchLucid_Unified_Schema.sql` must match generator output from `ArchLucid.sql` (**TB-066**).

Rollback-only and Baseline folder edits do not trigger these rules.

Before opening a PR with SQL changes, run the full local pre-push loop from `docs/CI_MIGRATION_CHECKLIST.md`.

---

## 6. Troubleshooting

| Symptom | Things to check |
|---------|------------------|
| **“Schema script not found”** (Persistence) | `ArchLucid.Persistence` build output contains **`Scripts/ArchLucid.sql`**; verify `ArchLucid.Persistence.csproj` includes **`Scripts\ArchLucid.sql`** with **`CopyToOutputDirectory`**. |
| **Missing tables on SQL Server** | DbUp errors on startup (API logs); run migrations manually in order if needed. Persistence bootstrap only runs when SQL storage is registered. |
| **Duplicate or wrong migration order** | Embedded resource names must sort correctly (`010` before `011`). |

---

## 7. Security & operations

- Scripts contain **no secrets**. Connection strings live in configuration (User Secrets, env, Key Vault, etc.).
- **Production:** Prefer controlled migration runs (CI/CD or DBA) over ad-hoc execution of `ArchLucid.sql`, unless you intentionally use it for greenfield provisioning.

---

## 8. Versioning

- Update the **migration catalog** (§4.2) when adding `0NN_*.sql`.
- This document’s last migration line should stay in sync with the highest `ArchLucid.Persistence/Migrations/0NN_*.sql` file.
