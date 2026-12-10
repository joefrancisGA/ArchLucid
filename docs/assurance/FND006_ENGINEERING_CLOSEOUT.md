> **Scope:** Contributor-reference engineering closeout for **FND-006** finding identity correlation on `main`. Not buyer copy. Snapshot merge keys and disposition transfer stay unchanged.

# FND-006 engineering closeout

**Closed:** 2026-12-10  
**Scope:** Additive finding identity correlation JSON Schema, catalog, and JSON Schema contract tests only.

## Delivered

- [ADR 0112](../architecture/adrs/0112-fnd-006-finding-identity-correlation.md) (**Accepted**).
- `schemas/findings/identity-correlation/1.0.0.schema.json` and [`catalog.json`](../../schemas/findings/catalog.json).
- `scripts/tests/test_fnd006_finding_identity.py` and `.github/workflows/fnd006-finding-identity.yml` (`workflow_dispatch` only; PR and push triggers stay in `ci.yml`).

## Not claimed

- Change to ADR 0063 normalizers, snapshot merge keys, or automatic cross-run disposition transfer.
- Resolution of policy-rule casing seam between application and decisioning producers.

## Follow-up

- Source DTO adapters, cross-tenant rejection tests, and authorized V2 cohort comparison before merge-key changes (see draft FND-006 ADR FND-062 sections).