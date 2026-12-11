> **Scope:** FND-055 entitlements at exchange-schema scope only.

# FND-055 subscription entitlements and packaging engineering closeout

**Closed:** 2026-12-11  
**Scope:** Feature gates and upgrade paths; offline fixture yields **entitlements_gap** under FND-054 `free_tier_gap`.

## Delivered

- [ADR 0160](../architecture/adrs/0160-fnd-055-subscription-entitlements-packaging.md) (**Accepted**).
- `schemas/architecture/subscription-entitlements-packaging/1.0.0.schema.json` and catalog record `architecture.subscription-entitlements-packaging`.
- `scripts/integration/fnd055_subscription_entitlements_packaging.py` and contract tests.
- `.github/workflows/fnd055-subscription-entitlements-packaging.yml` (`workflow_dispatch`).

## Not claimed

- Live billing provider configuration or runtime feature-gate enforcement.

## Follow-up

Customer ROI and operational savings metrics (FND-056) is the next Low foundations table row after FND-055.