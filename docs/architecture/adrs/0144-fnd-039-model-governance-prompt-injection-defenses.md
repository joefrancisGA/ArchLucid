> **Scope:** ADR 0144 — FND-039 model governance and prompt-injection defenses exchange (schema only).

# ADR 0144: FND-039 model governance and prompt-injection defenses

- **Status:** Accepted
- **Date:** 2026-12-11

## Context

False-positive / false-negative evaluation (FND-038) may remain `under_sampled`, limiting confidence in advisory routing. The active backlog row **FND-039** asks for **model governance and prompt-injection defenses**: trust boundaries, tool scopes, retrieval provenance, and audit.

This ADR closes **FND-039** at a read-only **governance document** declaring boundaries and controls linked to FND-038 verdicts—without deploying enforcement middleware or altering production tool registration.

## Decision

Accept **`schemas/architecture/model-governance-prompt-injection-defenses/1.0.0.schema.json`**, catalog record `architecture.model-governance-prompt-injection-defenses`, and reference assembly in `scripts/integration/fnd039_model_governance_prompt_injection_defenses.py`.

**Governance rules (v1.0.0):**

- `toolScopes` use `denyByDefault: true` with explicit `allowedToolIds`.
- `retrievalProvenanceRules` require citations and block unattributed retrieval in the envelope.
- `injectionDefenses` mark controls `enabled`, `degraded`, or `disabled`.
- Degraded tool guards when FND-038 verdict is `under_sampled` or `not_calibrated`.
- `advisoryGovernanceOnly: true` on every document.

**Explicit non-decisions:** no LLM firewall appliance, no automatic tool allowlist mutation, and no bypass of tenant authorization invariants.

## Consequences

- **Positive:** FND-039 engineering row closes at governance-envelope schema scope; routing and memory rows can reference stable verdict enums.
- **Follow-up:** Executable enforcement remains platform work tracked outside this exchange.