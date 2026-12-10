# FND-197 — cross-catalog foreign-key inventory (working)

**Status:** Phase 3 in progress (2026-12-10).  
**Contract:** [`PRODUCT_LINE_CATALOG_INTEGRATION_CONTRACT.md`](PRODUCT_LINE_CATALOG_INTEGRATION_CONTRACT.md)  
**Operator tables (bootstrap):** [`data/fnd197-securenow-operator-tables.v1.json`](data/fnd197-securenow-operator-tables.v1.json)

## `dbo.Runs` foreign keys in unified `ArchLucid.sql`

Enforced against drift: `ArchLucidRunsForeignKeyInventoryTests` (27 constraints).

| Constraint | Split impact |
| --- | --- |
| `FK_ComparisonRecords_Runs_LeftRunIdGuid` | Authority band — stays on architecture catalog |
| `FK_ComparisonRecords_Runs_RightRunIdGuid` | Authority band |
| `FK_AzureExtractorPackages_Runs` | **Split blocker example** — package band vs `Runs` if catalogs diverge |
| `FK_CloudInventoryExtractorPackages_Runs` | **Split blocker example** |
| `FK_ContextSnapshots_Runs_RunId` | Authority band |
| `FK_GraphSnapshots_Runs_RunId` | Authority band |
| `FK_FindingsSnapshots_Runs_RunId` | Authority band |
| `FK_DecisioningTraces_Runs_RunId` | Authority band |
| `FK_AgentTasks_Runs_RunId` | Authority band |
| `FK_AgentResults_Runs_RunId` | Authority band |
| `FK_AgentEvidencePackages_Runs_RunId` | Authority band |
| `FK_AgentExecutionTraces_Runs_RunId` | Authority band |
| `FK_GoldenManifests_Runs_RunId` | Authority band |
| `FK_ArtifactBundles_Runs_RunId` | Authority band |
| `FK_ArchitectureRunIdempotency_Runs_RunId` | Authority band |
| `FK_CommitRunIdempotency_Runs_RunId` | Authority band |
| `FK_IntegrationEventOutbox_Runs_RunId` | Shared catalog / events |
| `FK_RetrievalIndexingOutbox_Runs_RunId` | Authority-adjacent outbox |
| `FK_AuthorityPipelineWorkOutbox_Runs_RunId` | Authority-adjacent outbox |
| `FK_AlertRecords_Runs_RunId` | Governance / shared |
| `FK_AlertRecords_Runs_ComparedToRunId` | Governance / shared |
| `FK_AuditEvents_Runs_RunId` | Platform identity / shared |
| `FK_RecommendationRecords_Runs_RunId` | Governance / shared |
| `FK_RecommendationRecords_Runs_ComparedToRunId` | Governance / shared |
| `FK_ProvenanceSnapshots_Runs` | Authority band |
| `FK_RunTelemetry_Runs` | Authority band |
| `FK_RunStageOutcomes_Runs_RunId` | Authority band |

SecureNow **operator** tables (`SecureNowCollectionRuns`, trigger claims, capacity leases, analysis recovery jobs) store `RunId` / `SnapshotId` as **logical keys** — no `REFERENCES dbo.Runs` in `ArchLucid.SecureNow.sql`.

## Deferred (not in SecureNow-only bootstrap)

| Table | Reason |
| --- | --- |
| `dbo.PostureObservations` | FK to `dbo.AzureInventorySnapshots` (infra-evidence-shared) |
| `dbo.PostureBaselineBindings` | FK to posture observations and `dbo.AzureInventoryBaselines` |

## Remaining engineering

1. Band-removal migration: stop authoring new SecureNow-operator DDL in unified `ArchLucid.sql` once production uses second catalog.
2. Logical-key validation at write boundaries for `RunId` / `SnapshotId` on SecureNow catalog.
3. Disposable-SQL proof: two empty databases, two journals, zero cross-DB FK (ADR 0037 tenant isolation unchanged).