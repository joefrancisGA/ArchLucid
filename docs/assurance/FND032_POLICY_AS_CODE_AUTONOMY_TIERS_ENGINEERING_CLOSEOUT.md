> **Scope:** FND-032 policy-as-code autonomy tiers at exchange-schema scope only.

# FND-032 policy-as-code autonomy tiers engineering closeout

**Closed:** 2026-12-11  
**Scope:** Observe → deploy tier ladder with deny-by-default effective grants linked to FND-030/031 envelopes.

## Delivered

- [ADR 0137](../architecture/adrs/0137-fnd-032-policy-as-code-autonomy-tiers.md) (**Accepted**).
- `schemas/architecture/policy-as-code-autonomy-tiers/1.0.0.schema.json` and catalog record `architecture.policy-as-code-autonomy-tiers`.
- `scripts/integration/fnd032_policy_as_code_autonomy_tiers.py` and `scripts/tests/test_fnd032_policy_as_code_autonomy_tiers.py`.
- `.github/workflows/fnd032-policy-as-code-autonomy-tiers.yml` (`workflow_dispatch`).

## Not claimed

- Runtime policy engine, tenant configuration mutation, or production deploy authority.

## Follow-up

Verification harness for security corrections (FND-034) is the next Low foundations table row after FND-033.