> **Scope:** FND-027 remediation dependency plan at exchange-schema scope only.

# FND-027 remediation dependency plan engineering closeout

**Closed:** 2026-12-11  
**Scope:** Remediation step ordering, dependency DAG, mutex conflicts, and constraints exchange schema.

## Delivered

- [ADR 0132](../architecture/adrs/0132-fnd-027-remediation-dependency-plan.md) (**Accepted**).
- `schemas/architecture/remediation-dependency-plan/1.0.0.schema.json` and catalog record `architecture.remediation-dependency-plan`.
- `scripts/integration/fnd027_remediation_dependency_plan.py` and `scripts/tests/test_fnd027_remediation_dependency_plan.py`.
- `.github/workflows/fnd027-remediation-dependency-plan.yml` (`workflow_dispatch`).

## Not claimed

- Autonomous remediation execution, production mutation, or replacement of FND-007 proposal semantics.

## Follow-up

Remediation templates and policy packs (FND-028) is the next Low foundations table row after FND-027.