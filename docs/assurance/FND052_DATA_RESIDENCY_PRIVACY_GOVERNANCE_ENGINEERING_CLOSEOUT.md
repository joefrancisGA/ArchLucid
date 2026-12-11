> **Scope:** FND-052 data residency at exchange-schema scope only.

# FND-052 data residency and privacy governance engineering closeout

**Closed:** 2026-12-11  
**Scope:** Retention, deletion, minimization, regional routing, compliance policies; offline fixture yields **residency_gap** under FND-051 `recovery_gap`.

## Delivered

- [ADR 0157](../architecture/adrs/0157-fnd-052-data-residency-privacy-governance.md) (**Accepted**).
- `schemas/architecture/data-residency-privacy-governance/1.0.0.schema.json` and catalog record `architecture.data-residency-privacy-governance`.
- `scripts/integration/fnd052_data_residency_privacy_governance.py` and contract tests.
- `.github/workflows/fnd052-data-residency-privacy-governance.yml` (`workflow_dispatch`).

## Not claimed

- Automated data deletion, cross-region replication enforcement, or regulatory certification.

## Follow-up

Free-tier assessment isolation and quotas (FND-054) is the next Low foundations table row after FND-053 onboarding closeout.