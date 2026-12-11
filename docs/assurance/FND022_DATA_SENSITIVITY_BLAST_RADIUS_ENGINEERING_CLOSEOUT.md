> **Scope:** FND-022 data sensitivity and blast-radius at exchange-schema scope only.

# FND-022 data sensitivity and blast-radius engineering closeout

**Closed:** 2026-12-11  
**Scope:** Sensitivity and blast-radius exchange schema, catalog entry, reference builders over FND-016 graphs.

## Delivered

- [ADR 0127](../architecture/adrs/0127-fnd-022-data-sensitivity-blast-radius.md) (**Accepted**).
- `schemas/architecture/data-sensitivity-blast-radius/1.0.0.schema.json` and catalog record `architecture.data-sensitivity-blast-radius`.
- `scripts/integration/fnd022_data_sensitivity_blast_radius.py` and `scripts/tests/test_fnd022_data_sensitivity_blast_radius.py`.
- `.github/workflows/fnd022-data-sensitivity-blast-radius.yml` (`workflow_dispatch`).

## Not claimed

- DLP connectors, automatic cloud classification, or production blast-radius scoring APIs.
- Live sensitivity labeling without owner-authorized cohort (**G-OPS-31** / **M-321**).

## Follow-up

Identity privilege and trust graph closes at FND-023 ([FND023 closeout](FND023_IDENTITY_PRIVILEGE_TRUST_GRAPH_ENGINEERING_CLOSEOUT.md)).