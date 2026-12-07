# FND-124 — delivered reconciliation slice (engineering evidence)

**Engineering row closed:** [FND124 engineering closeout](FND124_ENGINEERING_CLOSEOUT.md). Owner/staging remainder → **G-ASSURANCE-25**, **G-OPS-28**, **G-ASSURANCE-26**.

This page records the bounded delivery that is already on `master` for inventory change journaling, missing-admission repair, and disposable SQL verification. It does **not** claim production Event Grid/Event Hubs ingestion, multi-diff coalescing, or full row closure for **FND-124**.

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
| Adversarial SQL (partial / orphan checkpoint) | `SqlInventoryChangeReconciliationTests` — partial captures and orphan checkpoint rows do not admit via repair |
| Hosted enablement checklist | [FND124_CHECKPOINT_HOSTED_ENABLEMENT.md](FND124_CHECKPOINT_HOSTED_ENABLEMENT.md) |

## Focused verification

```powershell
dotnet test ArchLucid.Persistence.Tests/ArchLucid.Persistence.Tests.csproj -c Release --filter "FullyQualifiedName~SqlInventoryChangeReconciliationTests"
```

## Remaining under FND-124

- Optional Azure Event Grid/Event Hubs adapters only when latency, retention, or completeness evidence justifies a new transport boundary.
- End-to-end event-triggered reassessment orchestration beyond the existing capture and admission repair path (selective reassessment journal semantics remain **FND-125** / **FND-086**).
- Multi-diff production coalescing in admission (shadow regressions exist; live coalesced chains remain open).
- Representative hosted verification that enabling the delivery checkpoint in production does not admit analysis without durable recovery wiring.
- Broader disposable SQL adversarial matrix (missed delete at scale, delivery failure injection) beyond partial/orphan checkpoint and the current reconciliation cases.
- Representative hosted staging run with checkpoint Enabled per [hosted enablement checklist](FND124_CHECKPOINT_HOSTED_ENABLEMENT.md).