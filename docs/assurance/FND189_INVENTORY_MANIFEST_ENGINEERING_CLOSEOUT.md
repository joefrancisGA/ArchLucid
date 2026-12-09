# FND-189 engineering closeout — strict inventory flattened-key manifest

**Status:** Engineering **closed** for delivered hosted-inventory scope (2026-12-08). Floor: [`INVENTORY_COMPLETENESS_AND_DATA_FLOW_FLOOR.md`](../securenow/INVENTORY_COMPLETENESS_AND_DATA_FLOW_FLOOR.md). **Not** AI egress FND-189 in [`FND189_ENGINEERING_CLOSEOUT.md`](FND189_ENGINEERING_CLOSEOUT.md).

Progress log (pre-close): [`FND189_INVENTORY_MANIFEST_ENGINEERING_PROGRESS.md`](FND189_INVENTORY_MANIFEST_ENGINEERING_PROGRESS.md).

## Shipped

| Area | Behavior |
| --- | --- |
| **Manifest/fixture CI** | Multi-family `fnd189-*-flattened-key-manifest.json` + paired fixture ARM resources |
| **Read registry** | `fnd189-registered-property-reads.json`; manifest ⊆ registry oracle |
| **Engine read guards** | `fnd189-engine-read-guard-oracle.json` + `InventoryFloorFnd189EngineReadGuardTests` |
| **Family coverage** | Every manifest ARM type appears in the read registry |
| **Runtime choke-point** | Embedded `fnd189-promised-key-index.json`; forensic auto-flatten skips unmanifested strict types |
| **Promised-read guard** | `AzureInventoryFlattenedKeyManifestPromisedReadGuard` at explicit read sites |
| **CI** | Optional-slices `InventoryFloorFnd189` dotnet filter + Python manifest smoke |

## Verification commands

```bash
dotnet test ArchLucid.Integrations.AzureExtractor.Tests --filter 'FullyQualifiedName~InventoryFloorFnd189'
dotnet test ArchLucid.Core.Tests --filter 'FullyQualifiedName~InventoryFloorFnd189EmbeddedPromisedKeyIndex|FullyQualifiedName~Merge_skips_unmanifested'
python3 scripts/tests/test_fnd189_inventory_storage_manifest_smoke.py
python3 scripts/tests/test_fnd189_inventory_manifest_closeout_smoke.py
```

## Open follow-ups

| Item | Notes |
| --- | --- |
| **Owner ACTIVE row** | Remove Medium inventory **FND-189** row after owner accepts this closeout |
| **Manifest expansion** | New ARM families add manifests, regenerate promised-key index, extend registry reads |

## Distinction

Inventory **FND-189** governs flattened-key strictness for hosted inventory materialize. AI exposure backlog IDs are unrelated unless explicitly cross-linked in the floor doc.