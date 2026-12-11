> **Scope:** ADR 0152 — FND-047 multi-tenant isolation verification exchange (schema only).

# ADR 0152: FND-047 multi-tenant isolation verification

- **Status:** Accepted
- **Date:** 2026-12-11

## Context

Architecture alternatives optimization (FND-046) may report **frontier_incomplete** while Pareto tradeoffs remain advisory. The active backlog row **FND-047** asks for **multi-tenant isolation verification**: cross-tenant tests, cryptographic boundaries, and access audits.

This ADR closes **FND-047** at a read-only **verification plan document** linked to FND-046 optimizer verdicts—without executing live cross-tenant probes or attesting production isolation.

## Decision

Accept **`schemas/architecture/multi-tenant-isolation-verification/1.0.0.schema.json`**, catalog record `architecture.multi-tenant-isolation-verification`, and reference assembly in `scripts/integration/fnd047_multi_tenant_isolation_verification.py`.

**Verification rules (v1.0.0):**

- `isolationTestCases` declare expected deny/no-leak outcomes per scope.
- `boundaryAssertions` reference tenant scope, encryption, and token audience controls.
- `verification_gap` when optimizer is `frontier_incomplete`.
- `verification_plan_ready` when optimizer is `frontier_ready`.
- `tenantIsolationVerificationPlanningOnly: true` on every document.

**Explicit non-decisions:** no live penetration tests, no cryptographic proof generation, and no substitution for tenant-isolation integration tests in product CI.

## Consequences

- **Positive:** FND-047 engineering row closes at verification-plan schema scope; secrets and connector credential rows can reference stable verification verdict enums.
- **Follow-up:** Executable cross-tenant test harnesses remain product and assurance work outside this exchange.