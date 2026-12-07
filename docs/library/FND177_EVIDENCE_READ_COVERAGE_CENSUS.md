> **Scope:** Contributor reference for remaining protected-read surfaces for FND-177 (follow-up to [FND177_EVIDENCE_READ_COVERAGE.md](FND177_EVIDENCE_READ_COVERAGE.md)).

# FND-177 evidence-read census (remaining)

| Surface class | Representative components | Census status |
| --- | --- | --- |
| HTTP controllers | Run manifest, findings export, explanation warm cache, inventory package download | Partial — architecture identity warm manifest and aggregate explanation share/cache regressions run in [FND-061](../../.github/workflows/fnd061-evidence-authorization.yml) (`ArchitectureIdentityWarmManifestShareAccessTests`, `ExplanationControllerShareAccessTests`); findings export and other downloads still open |
| Queue / async run replay | `ArchitectureRunAsyncOperationHostedService` dispatch guard | Focused wrong-project test shipped |
| Scheduled workers | Recurring architecture review schedule worker | First worker sampled in first slice |
| Outbox / deferred drains | DecisionEngine V2 node materialization worker | Focused scope-binding tests shipped |
| Durable SecureNow recovery | `SecureNowAnalysisDurableRecovery` admission re-read | Resume boundary covered in first slice |
| Shared caches | Draft warm paths (#8748), replay/findings/download (#8749) | Partial — record evidence at pinned revision |
| Metering / cache infra | `ApiRequestUsageEventBatchFlushHostedService`, Redis graph invalidation subscriber | **Metering-only (2026-12-05):** `ApiRequestUsageEventBatchFlushHostedService` drains `ApiRequestUsageEventBuffer` into usage persistence; no run/manifest/evidence hydration. Existing `ApiRequestUsageEventBatchFlushHostedServiceTests` cover buffer semantics only. Redis graph invalidation subscriber still **not censused**. |
| Billing / integration webhooks | Stripe / ITSM inbound handlers | **Not yet censused** — explicit actor paths only |
| Background catalog maintenance | Warm tenant catalog replenish, migration outbox drainer | **Not yet censused** |

Restore the named FND-061 merge requirement only after each remaining row has allowed/denied regressions or an explicit owner deferral with pinned revision evidence.