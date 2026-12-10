> **Scope:** Engineering closeout for FND-008 through FND-015 at the existing exchange schemas. This document does not authorize a production verifier, policy engine, or deployment change.

# FND-008 through FND-015 schema engineering closeout

**Closed:** 2026-12-10  
**Scope:** Accept the exchange schemas and contract tests already on master. No production adapter, policy engine, verifier, or deployment change.

| ID | Accepted ADR | Schema | Contract test |
| --- | --- | --- | --- |
| FND-008 | [ADR 0114](../architecture/adrs/0114-fnd-008-verification-outcome.md) | `schemas/remediation/verification-outcome/1.0.0.schema.json` | `scripts/tests/test_fnd008_verification_outcome.py` |
| FND-009 | [ADR 0115](../architecture/adrs/0115-fnd-009-audit-trace-correlation.md) | `schemas/audit/defense-trace/1.0.0.schema.json` | `scripts/tests/test_fnd009_audit_correlation.py` |
| FND-010 | [ADR 0116](../architecture/adrs/0116-fnd-010-authorization-decision-envelope.md) | `schemas/authorization/decision/1.0.0.schema.json` | `scripts/tests/test_fnd010_authorization_decision.py` |
| FND-011 | [ADR 0117](../architecture/adrs/0117-fnd-011-readonly-architecture-snapshot.md) | `schemas/architecture/read-only-snapshot/1.0.0.schema.json` | `scripts/tests/test_fnd011_readonly_snapshot.py` |
| FND-012 | [ADR 0118](../architecture/adrs/0118-fnd-012-risk-exposure-semantics.md) | `schemas/risk/exposure-semantics/1.0.0.schema.json` | `scripts/tests/test_fnd012_risk_semantics.py` |
| FND-013 | [ADR 0119](../architecture/adrs/0119-fnd-013-aspects-measurement-ledger.md) | `schemas/aspects/measurement-ledger/1.0.0.schema.json` | `scripts/tests/test_fnd013_aspects_ledger.py` |
| FND-014 | [ADR 0120](../architecture/adrs/0120-fnd-014-safe-dry-run.md) | `schemas/operations/safe-dry-run/1.0.0.schema.json` | `scripts/tests/test_fnd014_safe_dry_run.py` |
| FND-015 | [ADR 0121](../architecture/adrs/0121-fnd-015-rollout-rollback.md) | `schemas/operations/rollout-rollback/1.0.0.schema.json` | `scripts/tests/test_fnd015_rollout_rollback.py` |

Catalogs: `schemas/remediation/catalog.json`, `schemas/audit/catalog.json`, `schemas/authorization/catalog.json`, `schemas/architecture/catalog.json`, `schemas/risk/catalog.json`, `schemas/aspects/catalog.json`, `schemas/operations/catalog.json`.

CI: `.github/workflows/fnd008-015-schema-closeout.yml` (`workflow_dispatch` only; PR and push triggers stay in `ci.yml`).

## Not claimed

- Runtime verification, audit projection storage, or a policy decision point.
- A new graph HTTP API, IE-15 rescoring, or a production sandbox.
- Globally deduplicated Aspects LOC or a full historical workbook.
- Customer Azure mutation, Terraform apply, or live rollback.
- Reference simulators under `scripts/integration/fnd010_*.py`, `fnd011_snapshot_adapter.py`, `fnd014_isolated_dry_run.py`, and `fnd015_rollback_planner.py` as production controls.

## Left open on purpose

**FND-016** closed separately at ontology schema scope ([FND016 topology ontology closeout](FND016_TOPOLOGY_ONTOLOGY_ENGINEERING_CLOSEOUT.md)). **FND-017** through **FND-060** and **FND-200** through **FND-204** remain active proposals without this schema-only closeout shape.
