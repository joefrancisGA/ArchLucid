> **Scope:** FND-026 defensive hypothesis falsification at exchange-schema scope only.

# FND-026 defensive hypothesis falsification engineering closeout

**Closed:** 2026-12-11  
**Scope:** Competing vulnerability hypotheses, falsification checks, and uncertainty summary exchange schema.

## Delivered

- [ADR 0131](../architecture/adrs/0131-fnd-026-defensive-hypothesis-falsification.md) (**Accepted**).
- `schemas/architecture/defensive-hypothesis-falsification/1.0.0.schema.json` and catalog record `architecture.defensive-hypothesis-falsification`.
- `scripts/integration/fnd026_defensive_hypothesis_falsification.py` and `scripts/tests/test_fnd026_defensive_hypothesis_falsification.py`.
- `.github/workflows/fnd026-defensive-hypothesis-falsification.yml` (`workflow_dispatch`).

## Not claimed

- Live exploit execution, dynamic scanning, or automated buyer-facing finding closure.
- Replacement for human adjudication on decision-grade verdicts.

## Follow-up

Remediation planner and dependency DAG (FND-027) is the next Low foundations table row after FND-026.