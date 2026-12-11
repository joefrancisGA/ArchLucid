> **Scope:** FND-031 human-in-the-loop approval console at exchange-schema scope only.

# FND-031 human-in-the-loop approval console engineering closeout

**Closed:** 2026-12-11  
**Scope:** Impact summaries, explainability, approval evidence, and SoD verification linked to FND-029/030 envelopes.

## Delivered

- [ADR 0136](../architecture/adrs/0136-fnd-031-human-in-the-loop-approval-console.md) (**Accepted**).
- `schemas/architecture/human-in-the-loop-approval-console/1.0.0.schema.json` and catalog record `architecture.human-in-the-loop-approval-console`.
- `scripts/integration/fnd031_human_in_the_loop_approval_console.py` and `scripts/tests/test_fnd031_human_in_the_loop_approval_console.py`.
- `.github/workflows/fnd031-human-in-the-loop-approval-console.yml` (`workflow_dispatch`).

## Not claimed

- Operator console UI, notification channels, or production approval enforcement.

## Follow-up

Policy-as-code autonomy tiers (FND-032) is the next Low foundations table row after FND-031.