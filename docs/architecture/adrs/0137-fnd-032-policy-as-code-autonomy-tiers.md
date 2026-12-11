> **Scope:** ADR 0137 — FND-032 policy-as-code autonomy tiers exchange (schema only).

# ADR 0137: FND-032 policy-as-code autonomy tiers

- **Status:** Accepted
- **Date:** 2026-12-11

## Context

FND-030 and FND-031 define controller authority and human approval evidence. The active backlog row **FND-032** asks for **policy-as-code autonomy tiers**: observe, recommend, stage, approve, deploy with **deny by default**.

This ADR closes **FND-032** at a read-only **policy document** that declares tier definitions, capability catalog, rules, and effective grants mapped from FND-030 `stage_only` bounds—without deploying a policy engine or mutating tenant configuration.

## Decision

Accept **`schemas/architecture/policy-as-code-autonomy-tiers/1.0.0.schema.json`**, catalog record `architecture.policy-as-code-autonomy-tiers`, and reference evaluation in `scripts/integration/fnd032_policy_as_code_autonomy_tiers.py`.

**Policy rules (v1.0.0):**

- Five canonical tiers with explicit `precedenceRank`.
- `policyRules` use `allow` / `deny` effects with `requiredTier`.
- `effectiveGrants` report `granted` or `denied_*` outcomes under `denyByDefault: true`.
- `assignedAutonomyTier` may be derived from FND-030 `authorityBounds.autonomyTier`.

**Explicit non-decisions:** no OPA/Rego runtime, no Entra Conditional Access integration, and no automatic production deploy authority.

## Consequences

- **Positive:** FND-032 engineering row closes at tier-policy schema scope; downstream rows can reference stable grant statuses.
- **Follow-up:** Live policy distribution and enforcement remain owner-authorized platform work outside this exchange.