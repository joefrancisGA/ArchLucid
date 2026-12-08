# FND-124 — delivered reconciliation slice (engineering evidence)

**Engineering row closed:** [FND124 engineering closeout](FND124_ENGINEERING_CLOSEOUT.md). Owner/staging remainder → **G-ASSURANCE-25**, **G-OPS-28**, **G-ASSURANCE-26**.

This page records the bounded delivery that is already on `master` for inventory change journaling, missing-admission repair, and disposable SQL verification. Engineering row closure: [FND124 engineering closeout](FND124_ENGINEERING_CLOSEOUT.md). Owner remainder: **G-ASSURANCE-25**, **G-OPS-26**, **G-ASSURANCE-26**.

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

## Owner remainder (GTM — engineering row closed)

- **G-ASSURANCE-25** — transport adoption evidence and adapter decision.
- **G-OPS-26** — staging validation with checkpoint **Enabled** per [hosted enablement checklist](FND124_CHECKPOINT_HOSTED_ENABLEMENT.md).
- **G-ASSURANCE-26** — production coalescing + E2E event-triggered selective reassessment authorization.