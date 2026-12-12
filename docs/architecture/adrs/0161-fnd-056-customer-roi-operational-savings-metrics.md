> **Scope:** ADR 0161 — FND-056 customer ROI and operational savings metrics (schema only).

# ADR 0161: FND-056 customer ROI and operational savings metrics

- **Status:** Accepted
- **Date:** 2026-12-11

## Context

Subscription entitlements (FND-055) may report **entitlements_gap**. FND-056 covers verified hours saved, avoided exposure, and economic outcomes at planning scope only.

## Decision

Accept `schemas/architecture/customer-roi-operational-savings-metrics/1.0.0.schema.json`, catalog `architecture.customer-roi-operational-savings-metrics`, and `scripts/integration/fnd056_customer_roi_operational_savings_metrics.py`.

- `roi_metrics_gap` when entitlements is `entitlements_gap`.
- `roi_metrics_ready` when entitlements is `entitlements_plan_ready`.
- `customerRoiOperationalSavingsPlanningOnly: true`.

**Non-decisions:** no buyer ROI guarantees or published savings percentages.

## Consequences

FND-057 licensing rows can reference stable ROI verdict enums.