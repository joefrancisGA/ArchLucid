# FND-189 engineering progress — strict inventory manifest (in progress)

**Status:** Engineering **in progress** (2026-12-08). **Not** AI egress FND-189 in [`FND189_ENGINEERING_CLOSEOUT.md`](FND189_ENGINEERING_CLOSEOUT.md).

## Shipped so far

| Area | Behavior |
| --- | --- |
| **Manifest/fixture CI** | Multi-family `fnd189-*-flattened-key-manifest.json` + fixture ARM resources |
| **Read registry** | `fnd189-registered-property-reads.json` with manifest ⊆ registry oracle test |
| **Engine read guards** | `fnd189-engine-read-guard-oracle.json` + `InventoryFloorFnd189EngineReadGuardTests` (source literal + duplicate checks) |
| **Family coverage** | `InventoryFloorFnd189ManifestFamilyCoverageTests` — every manifest ARM type listed in registry |
| **Promised-read helper** | `AzureInventoryFlattenedKeyManifestPromisedReadGuard` (test harness today) |
| **CI** | Optional-slices `InventoryFloorFnd189` dotnet filter + Python smoke |

## Open before engineering close

| Item | Notes |
| --- | --- |
| **Runtime choke-point** | Wire promised-read guard at snapshot read/materialize boundary without loading assurance JSON in production hot path |
| **Owner sign-off** | ACTIVE row remains until closeout marked **closed** |

## Verification

```bash
dotnet test ArchLucid.Integrations.AzureExtractor.Tests --filter 'FullyQualifiedName~InventoryFloorFnd189'
python3 scripts/tests/test_fnd189_inventory_storage_manifest_smoke.py
```