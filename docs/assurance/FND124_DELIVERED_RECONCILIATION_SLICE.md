# FND-124 — delivered reconciliation slice (engineering — not row closure)

This page records the bounded delivery that is already on `master` for inventory change journaling, missing-admission repair, and disposable SQL verification. Reconciliation engineering closeout: [FND124_RECONCILIATION_ENGINEERING_CLOSEOUT.md](FND124_RECONCILIATION_ENGINEERING_CLOSEOUT.md). It does **not** claim production Event Grid/Event Hubs ingestion, multi-diff coalescing, or full **FND-124** row closure.

## Delivered

| Slice | Evidence |
| --- | --- |
| IE-06 journal semantics and stable deduplication keys | [FND-124 design](../architecture/FND124_INVENTORY_CHANGE_RECONCILIATION.md) |
| SecureNow recovery worker missing-admission repair | Same design doc — bounded sweep, backpressure, transactional admission keys |
| Disposable SQL reconciliation tests | `ArchLucid.Persistence.Tests/InfraEvidence/SqlInventoryChangeReconciliationTests.cs` |
| CI | `.github/workflows/fnd124-inventory-recovery.yml` |
| SQL delivery checkpoint + capture commit | `InventoryChangeDeliveryCheckpointApplied`, `SqlInventoryChangeDeliveryCheckpointStore`, materialize hook when `ArchLucid:InfraEvidence:InventoryChangeDeliveryCheckpoint:Enabled=true` |
| Hosted reconciliation cadence | `SecureNowAnalysisRecoveryHostedService` inventory admission sweep (~1 minute) when durable recovery is enabled |
| Checkpoint-backed admission repair | `SqlSecureNowAnalysisRecoveryJobs.ReconcileInventoryAdmissionsSql` second pass over `InventoryChangeDeliveryCheckpointApplied` when catalog poll misses a durable delivery |
| Adversarial SQL | `SqlInventoryChangeReconciliationTests` — partial/orphan checkpoint, repair cap, many missed deletes; `SqlInventoryChangeMaterializeDeliveryFailureTests` — conflicting checkpoint rolls back materialize |
| Hosted enablement checklist | [FND124_CHECKPOINT_HOSTED_ENABLEMENT.md](FND124_CHECKPOINT_HOSTED_ENABLEMENT.md) |

## Focused verification

```powershell
dotnet test ArchLucid.Persistence.Tests/ArchLucid.Persistence.Tests.csproj -c Release --filter "FullyQualifiedName~SqlInventoryChangeReconciliationTests"
```

## Remaining under FND-124 (backlog row stays Critical)

- Azure transport adapters per [transport adoption gate](../architecture/FND124_TRANSPORT_ADOPTION_GATE.md).
- End-to-end event-triggered reassessment orchestration beyond capture + admission repair (**FND-125** / **FND-086**).
- Multi-diff production coalescing in admission (shadow regressions exist; live coalesced chains remain open).
- Representative hosted staging with checkpoint **Enabled** per [hosted enablement checklist](FND124_CHECKPOINT_HOSTED_ENABLEMENT.md).