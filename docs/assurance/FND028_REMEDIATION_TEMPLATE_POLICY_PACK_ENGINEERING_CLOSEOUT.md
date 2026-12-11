> **Scope:** FND-028 remediation template policy pack at exchange-schema scope only.

# FND-028 remediation template policy pack engineering closeout

**Closed:** 2026-12-11  
**Scope:** Parameterized remediation templates, policy packs, and binding validation exchange schema.

## Delivered

- [ADR 0133](../architecture/adrs/0133-fnd-028-remediation-template-policy-pack.md) (**Accepted**).
- `schemas/architecture/remediation-template-policy-pack/1.0.0.schema.json` and catalog record `architecture.remediation-template-policy-pack`.
- `scripts/integration/fnd028_remediation_template_policy_pack.py` and `scripts/tests/test_fnd028_remediation_template_policy_pack.py`.
- `.github/workflows/fnd028-remediation-template-policy-pack.yml` (`workflow_dispatch`).

## Not claimed

- Live IaC apply, sandboxed executor behavior (FND-029), or org-wide policy pack publication.

## Follow-up

Sandboxed remediation executor (FND-029) is the next Low foundations table row after FND-028.