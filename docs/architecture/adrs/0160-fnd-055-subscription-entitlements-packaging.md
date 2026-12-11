> **Scope:** ADR 0160 — FND-055 subscription entitlements and packaging exchange (schema only).

# ADR 0160: FND-055 subscription entitlements and packaging

- **Status:** Accepted
- **Date:** 2026-12-11

## Context

Free-tier assessment isolation and quotas (FND-054) may report **free_tier_gap** before public assessment limits are plan-ready. The active backlog row **FND-055** asks for **subscription entitlements and packaging**: feature gates, metering boundaries, billing tiers, and upgrade paths.

This ADR closes **FND-055** at a read-only **entitlements document** linked to FND-054 free-tier verdicts—without configuring billing providers or enforcing live feature gates.

## Decision

Accept **`schemas/architecture/subscription-entitlements-packaging/1.0.0.schema.json`**, catalog record `architecture.subscription-entitlements-packaging`, and reference assembly in `scripts/integration/fnd055_subscription_entitlements_packaging.py`.

**Entitlements rules (v1.0.0):**

- `entitlementGates` declare feature, metering, billing-tier, and upgrade-path boundaries.
- `entitlements_gap` when free-tier is `free_tier_gap`.
- `entitlements_plan_ready` when free-tier is `free_tier_plan_ready`.
- `subscriptionEntitlementsPackagingPlanningOnly: true` on every document.

**Explicit non-decisions:** no Stripe catalog sync, no seat enforcement, and no automatic upgrade charging.

## Consequences

- **Positive:** FND-055 engineering row closes at packaging schema scope; ROI metrics rows can reference stable entitlements verdict enums.
- **Follow-up:** Billing integration and runtime gate enforcement remain product work outside this exchange.