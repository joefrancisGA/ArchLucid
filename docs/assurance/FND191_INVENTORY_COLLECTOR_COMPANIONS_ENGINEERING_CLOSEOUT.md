# FND-191 engineering closeout — inventory data-flow collector companions

**Status:** Engineering **closed** for delivered hosted-extractor companion scope (2026-12-08). Floor: [`INVENTORY_COMPLETENESS_AND_DATA_FLOW_FLOOR.md`](../securenow/INVENTORY_COMPLETENESS_AND_DATA_FLOW_FLOOR.md). **Not** AI exposure FND-191 in [`FND191_ENGINEERING_CLOSEOUT.md`](FND191_ENGINEERING_CLOSEOUT.md).

Progress log: [`FND191_INVENTORY_COLLECTOR_COMPANIONS_ENGINEERING_PROGRESS.md`](FND191_INVENTORY_COLLECTOR_COMPANIONS_ENGINEERING_PROGRESS.md).

## Shipped

| Area | Behavior |
| --- | --- |
| **Firewall routed subnets** | `firewallToSubnet` via `HostedAzureInventoryNetworkAssociationBuilder.FirewallRoutedSubnets` |
| **Floor companion oracle** | `fnd191-collector-companion-oracle.json` — PE, App Service, firewall association types |
| **Logic App companions** | Empty `logic-app-connections.json` explicit gap; workflow GET fixture + collector/ZIP tests when ARM returns rows |
| **PE / App Service** | Reuse `HostedAzureInventoryNetworkAssociationBuilder` (no SN-DF / SN-PE greenfield) |
| **CI** | `InventoryFloorFnd191*` integration tests + `test_fnd191_inventory_collector_companion_smoke.py` |

## Verification

```bash
dotnet test ArchLucid.Integrations.AzureExtractor.Tests --filter 'FullyQualifiedName~InventoryFloorFnd191'
python3 scripts/tests/test_fnd191_inventory_collector_companion_smoke.py
python3 scripts/tests/test_fnd191_inventory_collector_companion_closeout_smoke.py
```

## Open follow-ups (operational, not blocking close)

| Item | Notes |
| --- | --- |
| **Permission-limited tenants** | Collection failure rows remain explicit; not a silent omit |
| **ADF companions** | Covered by existing collector/ZIP paths exercised under **FND-190** package slices |

## Distinction

Inventory **FND-191** closes collector companion gaps for the data-flow floor. AI agentic posture **FND-191** is a separate closed program.