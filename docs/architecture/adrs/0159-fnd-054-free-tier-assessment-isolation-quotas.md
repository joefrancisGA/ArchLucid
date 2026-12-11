> **Scope:** ADR 0159 — FND-054 free-tier assessment isolation and quotas exchange (schema only).

# ADR 0159: FND-054 free-tier assessment isolation and quotas

- **Status:** Accepted
- **Date:** 2026-12-11

## Context

Customer onboarding and connector permissions (FND-053) may report **onboarding_gap** before least-privilege bootstrap is plan-ready. The active backlog row **FND-054** asks for **free-tier assessment isolation and quotas**: public-IP and architecture assessment, metering caps, and anti-abuse controls.

This ADR closes **FND-054** at a read-only **isolation quota document** linked to FND-053 onboarding verdicts—without enforcing live rate limits, billing meters, or anonymous production workloads.

## Decision

Accept **`schemas/architecture/free-tier-assessment-isolation-quotas/1.0.0.schema.json`**, catalog record `architecture.free-tier-assessment-isolation-quotas`, and reference assembly in `scripts/integration/fnd054_free_tier_assessment_isolation_quotas.py`.

**Free-tier rules (v1.0.0):**

- `isolationQuotas` declare assessment, metering, and anti-abuse limits.
- `free_tier_gap` when onboarding is `onboarding_gap`.
- `free_tier_plan_ready` when onboarding is `onboarding_plan_ready`.
- `freeTierAssessmentIsolationQuotasPlanningOnly: true` on every document.

**Explicit non-decisions:** no live quota enforcement, no payment gating, and no public-IP scanner deployment.

## Consequences

- **Positive:** FND-054 engineering row closes at free-tier schema scope; entitlements rows can reference stable free-tier verdict enums.
- **Follow-up:** Runtime metering and abuse prevention remain product work outside this exchange.