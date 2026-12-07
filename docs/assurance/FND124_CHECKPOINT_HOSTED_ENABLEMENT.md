# FND-124 — delivery checkpoint hosted enablement (engineering checklist)

Use this checklist before setting `ArchLucid:InfraEvidence:InventoryChangeDeliveryCheckpoint:Enabled=true` in a SQL-backed host. It does **not** authorize production enablement without owner staging sign-off.

## Required wiring

| Prerequisite | Why |
| --- | --- |
| SQL persistence with migration **455** applied | `dbo.InventoryChangeDeliveryCheckpointApplied` must exist |
| `SqlScopedInventoryChangeDeliveryCheckpoint` registered | `UnconfiguredInventoryChangeDeliveryCheckpoint` throws when Enabled without a durable store |
| Durable SecureNow analysis recovery enabled for the tenant pipeline | Materialize already commits admissions in the same transaction when recovery is on; checkpoint without recovery would not complete the handoff |
| `SecureNowAnalysisRecoveryHostedService` active on the SQL leader | Periodic `ReconcileInventoryAdmissionsAsync` sweep repairs missing admissions (catalog + checkpoint second pass) |

## Safe defaults (current product posture)

- Checkpoint **Enabled** defaults to **false** in configuration.
- Enabling checkpoint alone does **not** turn on Event Grid/Event Hubs or selective reassessment (**FND-125** / **FND-086**).

## Disposable verification

```powershell
dotnet test ArchLucid.Persistence.Tests/ArchLucid.Persistence.Tests.csproj -c Release --filter "FullyQualifiedName~SqlInventoryChangeReconciliationTests|FullyQualifiedName~SqlInventoryChangeDeliveryCheckpointTests"
dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj -c Release --filter "FullyQualifiedName~InventoryChangeDeliveryCheckpointTests"
```

CI: `.github/workflows/fnd124-inventory-recovery.yml`.

## Not covered by this checklist

- Latency/retention evidence for Azure transport adapters
- Multi-diff production coalescing in admission
- End-to-end event-triggered selective reassessment
- Engineering row closure (`FND124_ENGINEERING_CLOSEOUT.md`)