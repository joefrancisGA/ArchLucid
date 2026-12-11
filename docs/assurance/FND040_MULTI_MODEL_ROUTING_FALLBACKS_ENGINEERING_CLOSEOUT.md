> **Scope:** FND-040 multi-model routing at exchange-schema scope only.

# FND-040 multi-model routing fallbacks engineering closeout

**Closed:** 2026-12-11  
**Scope:** Evaluation-gated routes, fallback chains, budget envelope; offline fixture selects **fallback_active** when governance is needs_hardening.

## Delivered

- [ADR 0145](../architecture/adrs/0145-fnd-040-multi-model-routing-fallbacks.md) (**Accepted**).
- `schemas/architecture/multi-model-routing-fallbacks/1.0.0.schema.json` and catalog record `architecture.multi-model-routing-fallbacks`.
- `scripts/integration/fnd040_multi_model_routing_fallbacks.py` and contract tests.
- `.github/workflows/fnd040-multi-model-routing-fallbacks.yml` (`workflow_dispatch`).

## Not claimed

- Live provider routing, latency enforcement, spend metering, or production fallback execution.

## Follow-up

Decision explanation and evidence citations (FND-042) is the next Low foundations table row after FND-041.