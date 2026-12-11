> **Scope:** FND-043 cost-aware adaptive analysis at exchange-schema scope only.

# FND-043 cost-aware adaptive analysis engineering closeout

**Closed:** 2026-12-11  
**Scope:** Budget envelope, staged depth, information-gain floors, stop rules; offline fixture yields **staged_throttle** under FND-042 `citations_required`.

## Delivered

- [ADR 0148](../architecture/adrs/0148-fnd-043-cost-aware-adaptive-analysis.md) (**Accepted**).
- `schemas/architecture/cost-aware-adaptive-analysis/1.0.0.schema.json` and catalog record `architecture.cost-aware-adaptive-analysis`.
- `scripts/integration/fnd043_cost_aware_adaptive_analysis.py` and contract tests.
- `.github/workflows/fnd043-cost-aware-adaptive-analysis.yml` (`workflow_dispatch`).

## Not claimed

- Live token metering, autoscaled workers, or production stop-rule enforcement.

## Follow-up

Resilience and contingency analysis (FND-045) is the next Low foundations table row after FND-044.