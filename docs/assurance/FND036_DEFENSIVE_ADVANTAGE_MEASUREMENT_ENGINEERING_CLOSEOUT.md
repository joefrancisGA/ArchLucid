> **Scope:** FND-036 defensive advantage measurement at exchange-schema scope only.

# FND-036 defensive advantage measurement engineering closeout

**Closed:** 2026-12-11  
**Scope:** Censored outcome observations derived from FND-035 runs; offline fixture yields `censored_majority`.

## Delivered

- [ADR 0141](../architecture/adrs/0141-fnd-036-defensive-advantage-measurement.md) (**Accepted**).
- `schemas/architecture/defensive-advantage-measurement/1.0.0.schema.json` and catalog record `architecture.defensive-advantage-measurement`.
- `scripts/integration/fnd036_defensive_advantage_measurement.py` and `scripts/tests/test_fnd036_defensive_advantage_measurement.py`.
- `.github/workflows/fnd036-defensive-advantage-measurement.yml` (`workflow_dispatch`).

## Not claimed

- Live time-to-exploit telemetry, verified remediation attestation in production, or statistical survival models.

## Follow-up

Model governance and prompt-injection defenses (FND-039) is the next Low foundations table row after FND-038.