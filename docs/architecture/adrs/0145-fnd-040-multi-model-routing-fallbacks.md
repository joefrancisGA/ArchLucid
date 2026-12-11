> **Scope:** ADR 0145 — FND-040 multi-model routing and fallbacks exchange (schema only).

# ADR 0145: FND-040 multi-model routing and model fallbacks

- **Status:** Accepted
- **Date:** 2026-12-11

## Context

Model governance (FND-039) may require hardening before expanding tool or provider authority. The active backlog row **FND-040** asks for **multi-model routing and fallbacks**: evaluation-gated providers, budgets, latency limits, and fail-closed behavior.

This ADR closes **FND-040** at a read-only **routing document** with provider routes, fallback chains, budget envelope, and a routing decision linked to FND-039—without invoking live LLM APIs or changing workspace model defaults.

## Decision

Accept **`schemas/architecture/multi-model-routing-fallbacks/1.0.0.schema.json`**, catalog record `architecture.multi-model-routing-fallbacks`, and reference assembly in `scripts/integration/fnd040_multi_model_routing_fallbacks.py`.

**Routing rules (v1.0.0):**

- Each `providerRoute` carries `evaluationGateStatus` and `maxLatencyMs`.
- `fallbackChains` set `failClosedOnExhaustion: true`.
- Primary degraded under `needs_hardening` selects a passed fallback when available.
- `fail_closed` when governance is `blocked` or no passed route remains.
- `evaluationGatedOnly: true` on every document.

**Explicit non-decisions:** no dynamic provider registry, no automatic model billing, and no override of workspace model allowlist policy.

## Consequences

- **Positive:** FND-040 engineering row closes at routing-plan schema scope; memory and learning rows can reference stable routing verdicts.
- **Follow-up:** Live router implementation remains platform work outside this exchange.