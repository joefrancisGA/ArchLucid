# FND-190 engineering closeout — inventory data-flow floor (in progress)

**Status:** Engineering **in progress** (2026-12-08). **Not** AI exposure FND-190 in [`FND190_ENGINEERING_CLOSEOUT.md`](FND190_ENGINEERING_CLOSEOUT.md). Floor: [`INVENTORY_COMPLETENESS_AND_DATA_FLOW_FLOOR.md`](../securenow/INVENTORY_COMPLETENESS_AND_DATA_FLOW_FLOOR.md).

## Shipped so far

| Area | Behavior |
| --- | --- |
| **Oracle** | `AzureInventoryDataFlowFloorOracle` + gap kinds (source card, movement edge, store-reaching hop) |
| **Captions** | `InventoryDiagramDataFlowFloorGapCaptionApplier` via `DiagramAstFromGraphCompiler` in Data flow mode |
| **Assurance** | Parameterized cases under `tests/assurance/inventory-floor/fnd190-data-flow-floor-oracle-*-case.json` (incl. Logic App `logicAppConnection` movement edge) |
| **Package slice** | `InventoryFloorFnd190PackageSliceTests` — manual ZIP + hosted golden ADF and PE/storage network companion paths |
| **CI smoke** | Python oracle stubs + optional-slices `InventoryFloorFnd190PackageSliceTests` filter |

## Verification

```bash
dotnet test ArchLucid.Core.Tests --filter 'FullyQualifiedName~AzureInventoryDataFlowFloorOracle'
dotnet test ArchLucid.ArtifactSynthesis.Tests --filter 'FullyQualifiedName~InventoryDiagramDataFlowFloorGapCaptionApplier'
dotnet test ArchLucid.Application.Tests --filter 'FullyQualifiedName~InventoryFloorFnd190PackageSliceTests'
python3 scripts/tests/test_fnd190_inventory_data_flow_floor_smoke.py
```

## Open before engineering close

| Item | Notes |
| --- | --- |
| **Broader hosted scenarios** | Beyond ADF package-slice golden ZIP (storage/PE golden path optional) |
| **Owner sign-off** | Do not remove ACTIVE row until closeout marked **closed** |