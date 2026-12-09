# FND-194 engineering progress — forensic reader GET budget and package guardrails (in progress)

**Status:** Engineering **closed** (2026-12-08). See [`FND194_INVENTORY_GUARDRAILS_ENGINEERING_CLOSEOUT.md`](FND194_INVENTORY_GUARDRAILS_ENGINEERING_CLOSEOUT.md). Distinct from unrelated backlog IDs that reuse **194**.

## Shipped so far

| Area | Behavior |
| --- | --- |
| **Per-subscription GET budget** | `HostedAzureForensicArmReaderGetBudgetPolicy` wired into forensic document collector |
| **List truncation heuristics** | Type-aware `NeedsReaderGet` via `HostedAzureArmListDocumentTypeTruncationHeuristics` |
| **Oracle fixtures** | `fnd194-forensic-get-budget-oracle-case.json`, `fnd194-list-truncation-heuristic-cases.json` |
| **Package guardrails** | `fnd194-package-byte-size-oracle-case.json`, golden forensic ZIP round-trip case |
| **Tests** | `InventoryFloorFnd194GuardrailsOracleTests`; collector/completeness suites; Python smokes |
| **CI** | Optional-slices dotnet filter + `test_fnd194_forensic_reader_get_budget_smoke.py` |

## Verification

```bash
dotnet test ArchLucid.Integrations.AzureExtractor.Tests --filter 'FullyQualifiedName~InventoryFloorFnd194'
python3 scripts/tests/test_fnd194_forensic_reader_get_budget_smoke.py
python3 scripts/tests/test_fnd194_inventory_guardrails_id_smoke.py
```