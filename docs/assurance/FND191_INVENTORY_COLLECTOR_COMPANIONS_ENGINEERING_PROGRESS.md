# FND-191 engineering progress — inventory data-flow collector companions (in progress)

**Status:** Engineering **closed** (2026-12-08). See [`FND191_INVENTORY_COLLECTOR_COMPANIONS_ENGINEERING_CLOSEOUT.md`](FND191_INVENTORY_COLLECTOR_COMPANIONS_ENGINEERING_CLOSEOUT.md). **Not** AI exposure FND-191 in [`FND191_ENGINEERING_CLOSEOUT.md`](FND191_ENGINEERING_CLOSEOUT.md). Floor: [`INVENTORY_COMPLETENESS_AND_DATA_FLOW_FLOOR.md`](../securenow/INVENTORY_COMPLETENESS_AND_DATA_FLOW_FLOOR.md).

## Shipped so far

| Area | Behavior |
| --- | --- |
| **Firewall routed subnets** | `firewallToSubnet` via `HostedAzureInventoryNetworkAssociationBuilder.FirewallRoutedSubnets` |
| **Companion oracle** | `fnd191-collector-companion-oracle.json` + `InventoryFloorFnd191CollectorCompanionOracleTests` |
| **Logic App empty ZIP** | Explicit `logic-app-connections.json` `[]` when collection yields no rows |
| **Logic App ARM rows** | Fixture `fnd191-logic-app-workflow-reader-get.json`; collector + ZIP serialization tests |
| **CI** | `test_fnd191_inventory_collector_companion_smoke.py` + optional-slices FND-191 dotnet filters |

## Verification

```bash
dotnet test ArchLucid.Integrations.AzureExtractor.Tests --filter 'FullyQualifiedName~InventoryFloorFnd191'
python3 scripts/tests/test_fnd191_inventory_collector_companion_smoke.py
```