> **Scope:** ADR 0146 — FND-041 agent memory and learning safeguards exchange (schema only).

# ADR 0146: FND-041 agent memory and learning safeguards

- **Status:** Accepted
- **Date:** 2026-12-11

## Context

Multi-model routing (FND-040) may activate fallbacks when governance requires hardening. The active backlog row **FND-041** asks for **agent memory and learning safeguards**: evidence-backed updates, feedback review, and drift and poisoning controls.

This ADR closes **FND-041** at a read-only **memory safeguards document** linked to FND-040 routing verdicts—without implementing durable memory stores or automated learning pipelines.

## Decision

Accept **`schemas/architecture/agent-memory-learning-safeguards/1.0.0.schema.json`**, catalog record `architecture.agent-memory-learning-safeguards`, and reference assembly in `scripts/integration/fnd041_agent_memory_learning_safeguards.py`.

**Safeguard rules (v1.0.0):**

- `updatePolicies` require evidence citations and disallow unattributed retrieval.
- `feedbackReviewQueues` surface pending operator feedback when routing is degraded.
- `driftControls` degrade under `fallback_active` routing.
- `poisoningControls` quarantine or human-review untrusted sources with `failClosed: true`.
- `human_review_required` learning verdict when fallback routing or degraded drift controls apply.
- `evidenceGatedLearningOnly: true` on every document.

**Explicit non-decisions:** no vector database provisioning, no RLHF training loops, and no bypass of tenant isolation for memory partitions.

## Consequences

- **Positive:** FND-041 engineering row closes at safeguards-envelope schema scope; explanation and simulation rows can reference stable learning verdict enums.
- **Follow-up:** Executable memory enforcement remains platform work outside this exchange.