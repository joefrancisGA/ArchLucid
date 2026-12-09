# FND-189 engineering progress — strict inventory manifest (in progress)

**Status:** Engineering **in progress** (2026-12-08). **Not** AI egress FND-189 in [`FND189_ENGINEERING_CLOSEOUT.md`](FND189_ENGINEERING_CLOSEOUT.md).

## Shipped so far

| Area | Behavior |
| --- | --- |
| **Manifest/fixture CI** | Multi-family `fnd189-*-flattened-key-manifest.json` + fixture ARM resources |
| **Read registry** | `fnd189-registered-property-reads.json` with manifest ⊆ registry oracle test |
| **Engine read guards** | `fnd189-engine-read-guard-oracle.json` + `InventoryFloorFnd189EngineReadGuardTests` (source literal + duplicate checks) |
| **Family coverage** | `InventoryFloorFnd189ManifestFamilyCoverageTests` — every manifest ARM type listed in registry |
| **Promised-read helper** | `AzureInventoryFlattenedKeyManifestPromisedReadGuard` (explicit read sites) |
| **Runtime choke-point** | `AzureInventoryFlattenedKeyManifestEmbeddedPromisedKeyIndex` + forensic auto-flatten skip for unmanifested strict types |
| **Promised-key index** | `fnd189-promised-key-index.json` (assurance + embedded Core copy; Python rebuild parity check) |
| **CI** | Optional-slices `InventoryFloorFnd189` dotnet filter + Python smoke |

## Open before engineering close

| Item | Notes |
| --- | --- |
| **Owner sign-off** | ACTIVE row remains until closeout marked **closed** |

## Verification

```bash
dotnet test ArchLucid.Integrations.AzureExtractor.Tests --filter 'FullyQualifiedName~InventoryFloorFnd189'
python3 scripts/tests/test_fnd189_inventory_storage_manifest_smoke.py
```