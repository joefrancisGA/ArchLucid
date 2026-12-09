# FND-188 engineering closeout — inventory auto-flatten from forensic ARM

**Status:** Engineering **closed** for delivered snapshot-materialize scope (2026-12-08). **Not** AI exposure FND-188 in [`FND188_ENGINEERING_CLOSEOUT.md`](FND188_ENGINEERING_CLOSEOUT.md). Floor: [`INVENTORY_COMPLETENESS_AND_DATA_FLOW_FLOOR.md`](../securenow/INVENTORY_COMPLETENESS_AND_DATA_FLOW_FLOOR.md).

## Shipped

| Area | Behavior |
| --- | --- |
| **Auto-flatten** | `AzureInventoryForensicArmPropertyAutoFlattener` merges scalar paths from hydrated **FND-187** forensic JSON during snapshot materialize |
| **Precedence** | Curated `resources.json` / expander keys win until **FND-189** manifest parity work extends strict coverage |
| **Runtime gate** | `AzureInventoryImportedSnapshotPropertyGate` (App Service `runtime.*` allowlist only) |
| **Payload cap** | 32 KiB added auto-flatten UTF-8 per resource; `inventoryForensicAutoFlatten.*` metadata points at `arm-resource-documents.json` |
| **Secrets** | FND-186 placeholder + sensitive leaf handling preserved |

**PR track:** [#10294](https://github.com/joefrancisGA/ArchLucid/pull/10294) (`cursor/fnd-188-inventory-auto-flatten-2916`).

## Verification

```bash
dotnet test ArchLucid.Core.Tests --filter 'FullyQualifiedName~AzureInventoryForensicArmPropertyAutoFlattener'
dotnet test ArchLucid.Application.Tests --filter 'FullyQualifiedName~AzureInventorySnapshotMaterializerForensicArm'
python3 scripts/tests/test_fnd188_inventory_auto_flatten_closeout_smoke.py
```

## Open follow-ups (downstream / optional)

| Item | Backlog |
| --- | --- |
| **Strict manifest CI** | **FND-189** — storage family phase started on same PR branch; engine read-registry guard still open |
| **Materialize metrics** | Optional persisted auto-flatten counts |
| **Extractor-time flatten** | Not required when forensic hydrate path is present |