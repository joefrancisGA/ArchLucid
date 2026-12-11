> **Scope:** FND-037 risk reduction impact estimator at exchange-schema scope only.

# FND-037 risk reduction impact estimator engineering closeout

**Closed:** 2026-12-11  
**Scope:** Segment impact estimates with uncertainty bounds derived from FND-036 `censored_majority` posture (`bounded_only` offline fixture).

## Delivered

- [ADR 0142](../architecture/adrs/0142-fnd-037-risk-reduction-impact-estimator.md) (**Accepted**).
- `schemas/architecture/risk-reduction-impact-estimator/1.0.0.schema.json` and catalog record `architecture.risk-reduction-impact-estimator`.
- `scripts/integration/fnd037_risk_reduction_impact_estimator.py` and `scripts/tests/test_fnd037_risk_reduction_impact_estimator.py`.
- `.github/workflows/fnd037-risk-reduction-impact-estimator.yml` (`workflow_dispatch`).

## Not claimed

- HRIS or population census feeds, formal causal inference, or published customer impact metrics.

## Follow-up

Model governance and prompt-injection defenses (FND-039) is the next Low foundations table row after FND-038.