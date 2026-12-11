> **Scope:** FND-039 model governance at exchange-schema scope only.

# FND-039 model governance prompt injection defenses engineering closeout

**Closed:** 2026-12-11  
**Scope:** Trust boundaries, deny-by-default tool scopes, retrieval provenance rules, and injection defense statuses; offline fixture `needs_hardening` when FND-038 is under_sampled.

## Delivered

- [ADR 0144](../architecture/adrs/0144-fnd-039-model-governance-prompt-injection-defenses.md) (**Accepted**).
- `schemas/architecture/model-governance-prompt-injection-defenses/1.0.0.schema.json` and catalog record `architecture.model-governance-prompt-injection-defenses`.
- `scripts/integration/fnd039_model_governance_prompt_injection_defenses.py` and contract tests.
- `.github/workflows/fnd039-model-governance-prompt-injection-defenses.yml` (`workflow_dispatch`).

## Not claimed

- Runtime prompt-injection filtering, tool policy enforcement, or production retrieval audit pipelines.

## Follow-up

Multi-model routing and model fallbacks (FND-040) is the next Low foundations table row after FND-039.