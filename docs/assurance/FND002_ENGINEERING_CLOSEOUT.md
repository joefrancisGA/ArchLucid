> **Scope:** Contributor-reference engineering closeout for **FND-002** semver cross-product JSON Schema envelopes on `main`. Not buyer copy. Transport wiring and .NET producers stay on follow-up integration rows.

# FND-002 engineering closeout

**Closed:** 2026-12-10  
**Scope:** JSON Schema envelopes, catalog, fixtures, and Python compatibility tests. No transport wiring, no .NET producers, and no enabled remediation execution.

## Delivered

- [ADR 0108](../architecture/adrs/0108-fnd-002-versioned-cross-product-contracts.md) (**Accepted**).
- [`schemas/cross-product/catalog.json`](../../schemas/cross-product/catalog.json) — six v1.0.0 contracts aligned to the FND-001 handoff.
- `scripts/tests/test_fnd002_contract.py` — catalog resolution, valid/invalid fixtures, architecture-snapshot regressions.
- Workflow `.github/workflows/fnd002-contract-compatibility.yml` — `workflow_dispatch` only, same as FND-008 and FND-009. PR and push triggers stay in `ci.yml`.
- [`FND-002_SOURCE_CONTRACT_INVENTORY.md`](../architecture/FND-002_SOURCE_CONTRACT_INVENTORY.md) updated.

## Not claimed

- Live producer/consumer endpoints or Service Bus binding.
- Trusted digest verification, cross-tenant rejection, or idempotency stores (FND-005, FND-009, FND-010).
- Migration of existing `GraphSnapshot` / `Finding` DTOs to these envelopes.

## Follow-up

- Staged integration per [`FND-001-015_INITIAL_INTEGRATION_REVIEW.md`](../architecture/FND-001-015_INITIAL_INTEGRATION_REVIEW.md): FND-011 read-only adapter, FND-005 evidence verification, then authorization and remediation orchestration rows.