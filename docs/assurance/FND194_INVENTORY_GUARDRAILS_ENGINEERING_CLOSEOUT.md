# FND-194 engineering closeout — forensic reader GET budget and package guardrails

**Status:** Engineering **closed** for delivered hosted forensic collection scope (2026-12-08). Floor: [`INVENTORY_COMPLETENESS_AND_DATA_FLOW_FLOOR.md`](../securenow/INVENTORY_COMPLETENESS_AND_DATA_FLOW_FLOOR.md). Distinct from unrelated backlog IDs that reuse **194**.

Progress log: [`FND194_INVENTORY_GUARDRAILS_ENGINEERING_PROGRESS.md`](FND194_INVENTORY_GUARDRAILS_ENGINEERING_PROGRESS.md).

## Shipped

| Area | Behavior |
| --- | --- |
| **Per-subscription GET budget** | `HostedAzureForensicArmReaderGetBudgetPolicy` in forensic document collector |
| **List truncation heuristics** | Type-aware `NeedsReaderGet` via `HostedAzureArmListDocumentTypeTruncationHeuristics` |
| **Oracle fixtures** | `fnd194-forensic-get-budget-oracle-case.json`, `fnd194-list-truncation-heuristic-cases.json` |
| **Package guardrails** | `fnd194-package-byte-size-oracle-case.json`, golden forensic ZIP round-trip case |
| **Tests / CI** | `InventoryFloorFnd194GuardrailsOracleTests`, collector/completeness suites, Python smokes |

## Verification

```bash
dotnet test ArchLucid.Integrations.AzureExtractor.Tests --filter 'FullyQualifiedName~InventoryFloorFnd194'
python3 scripts/tests/test_fnd194_forensic_reader_get_budget_smoke.py
python3 scripts/tests/test_fnd194_inventory_guardrails_id_smoke.py
python3 scripts/tests/test_fnd194_inventory_guardrails_closeout_smoke.py
```

## Open follow-ups (optional hardening)

| Item | Notes |
| --- | --- |
| **Golden ZIP breadth** | Additional ARM families beyond current oracle fixtures as collections grow |
| **FND-187 stub replacement** | Collection-wide GET cap stubs superseded by per-subscription policy where wired |

## Distinction

Inventory **FND-194** is comprehensive-collection cost and size guardrails for hosted inventory. Inventory **FND-192** was renumbered to inventory **FND-194**; **AI exposure FND-192** is a separate/unrelated item.
