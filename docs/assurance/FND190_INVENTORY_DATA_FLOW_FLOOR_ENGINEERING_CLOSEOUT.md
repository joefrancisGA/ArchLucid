# FND-190 engineering closeout — inventory data-flow floor

**Status:** Engineering **closed** for delivered oracle, caption, and package-slice scope (2026-12-08). **Not** AI exposure FND-190 in [`FND190_ENGINEERING_CLOSEOUT.md`](FND190_ENGINEERING_CLOSEOUT.md). Floor: [`INVENTORY_COMPLETENESS_AND_DATA_FLOW_FLOOR.md`](../securenow/INVENTORY_COMPLETENESS_AND_DATA_FLOW_FLOOR.md).

## Shipped

| Area | Behavior |
| --- | --- |
| **Oracle** | `AzureInventoryDataFlowFloorOracle` — source card, movement edge, store-reaching hop gaps with `InsufficientEvidence` captions |
| **Captions** | `InventoryDiagramDataFlowFloorGapCaptionApplier` via `DiagramAstFromGraphCompiler` in Data flow mode |
| **Assurance** | Parameterized cases under `tests/assurance/inventory-floor/fnd190-data-flow-floor-oracle-*-case.json` (ADF movement, Logic App movement, store hop) |
| **Package slice** | `InventoryFloorFnd190PackageSliceTests` — manual ADF ZIP, hosted golden ADF companions, hosted PE/storage network companions |
| **CI smoke** | `test_fnd190_inventory_data_flow_floor_smoke.py` + optional-slices dotnet filters |

## Verification

```bash
dotnet test ArchLucid.Core.Tests --filter 'FullyQualifiedName~AzureInventoryDataFlowFloorOracle'
dotnet test ArchLucid.ArtifactSynthesis.Tests --filter 'FullyQualifiedName~InventoryDiagramDataFlowFloorGapCaptionApplier'
dotnet test ArchLucid.Application.Tests --filter 'FullyQualifiedName~InventoryFloorFnd190PackageSliceTests'
python3 scripts/tests/test_fnd190_inventory_data_flow_floor_smoke.py
python3 scripts/tests/test_fnd190_inventory_data_flow_closeout_smoke.py
```

## Open follow-ups (optional)

| Item | Notes |
| --- | --- |
| **Live compile proof** | End-to-end Data flow diagram captions on every hosted tenant shape — package slices cover canonical floor paths |
| **Forest diagram** | Comprehensive inventory forest unchanged per floor decision |

## Distinction

Inventory **FND-190** governs Data flow honesty for evidenced sources, movement, and store-reaching hops. AI privilege-path **FND-190** is a separate closed program.