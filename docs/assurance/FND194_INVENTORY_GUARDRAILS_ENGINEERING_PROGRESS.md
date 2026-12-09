# FND-194 engineering progress — forensic reader GET budget and package guardrails (in progress)

**Status:** Engineering **in progress** (2026-12-08). Distinct from unrelated backlog IDs that reuse **194**.

## Shipped so far

| Area | Behavior |
| --- | --- |
| **Per-subscription GET budget** | `HostedAzureForensicArmReaderGetBudgetPolicy` wired into forensic document collector |
| **List truncation heuristics** | Type-aware `NeedsReaderGet` via `HostedAzureArmListDocumentTypeTruncationHeuristics` |
| **Oracle fixtures** | `fnd194-forensic-get-budget-oracle-case.json`, `fnd194-list-truncation-heuristic-cases.json` |
| **Package guardrails** | `fnd194-package-byte-size-oracle-case.json`, golden forensic ZIP round-trip case |
| **Tests** | `InventoryFloorFnd194GuardrailsOracleTests`; collector/completeness suites; Python smokes |
| **CI** | Optional-slices dotnet filter + `test_fnd194_forensic_reader_get_budget_smoke.py` |

## Open before engineering close

| Item | Notes |
| --- | --- |
| **Formal closeout** | Mark ACTIVE row closed after owner sign-off; mirror FND-187 closeout pattern |
| **Hosted breadth** | Additional golden ZIP families beyond current oracle cases as needed |

## Verification

```bash
dotnet test ArchLucid.Integrations.AzureExtractor.Tests --filter 'FullyQualifiedName~InventoryFloorFnd194'
python3 scripts/tests/test_fnd194_forensic_reader_get_budget_smoke.py
python3 scripts/tests/test_fnd194_inventory_guardrails_id_smoke.py
```