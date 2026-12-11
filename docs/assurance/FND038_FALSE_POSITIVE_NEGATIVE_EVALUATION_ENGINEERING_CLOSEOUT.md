> **Scope:** FND-038 false-positive / false-negative evaluation at exchange-schema scope only.

# FND-038 false-positive negative evaluation engineering closeout

**Closed:** 2026-12-11  
**Scope:** FP/FN calibration metrics and conformal routing pilot stats; offline fixture is `under_sampled` with coverage findings.

## Delivered

- [ADR 0143](../architecture/adrs/0143-fnd-038-false-positive-negative-evaluation.md) (**Accepted**).
- `schemas/architecture/false-positive-negative-evaluation/1.0.0.schema.json` and catalog record `architecture.false-positive-negative-evaluation`.
- `scripts/integration/fnd038_false_positive_negative_evaluation.py` and `scripts/tests/test_fnd038_false_positive_negative_evaluation.py`.
- `.github/workflows/fnd038-false-positive-negative-evaluation.yml` (`workflow_dispatch`).

## Not claimed

- Independently labeled live cohorts, conformal model training, or advisory routing enablement in product.

## Follow-up

Model governance and prompt-injection defenses (FND-039) is the next Low foundations table row after FND-038. Long-form conformal pilot acceptance criteria remain in [ACTIVE_TECHNICAL_BACKLOG.md](../ACTIVE_TECHNICAL_BACKLOG.md) under FND-038 pilot notes for owner execution.