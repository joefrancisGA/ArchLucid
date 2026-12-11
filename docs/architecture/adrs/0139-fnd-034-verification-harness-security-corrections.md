> **Scope:** ADR 0139 — FND-034 verification harness for security corrections exchange (schema only).

# ADR 0139: FND-034 verification harness for security corrections

- **Status:** Accepted
- **Date:** 2026-12-11

## Context

Change concurrency reporting (FND-033) and remediation autonomy (FND-030–032) need verifiable evidence before security corrections ship. The active backlog row **FND-034** asks for a **verification harness**: static and dynamic tests, regression tests, exploitability checks, and rollback tests.

This ADR closes **FND-034** at a read-only **harness document** that records verification suite outcomes and a release gate verdict linked to FND-033 conflict posture—without executing production security tests or mutating workloads.

## Decision

Accept **`schemas/architecture/verification-harness-security-corrections/1.0.0.schema.json`**, catalog record `architecture.verification-harness-security-corrections`, and reference evaluation in `scripts/integration/fnd034_verification_harness_security_corrections.py`.

**Harness rules (v1.0.0):**

- Five canonical `verificationSuites`: static, dynamic, regression, exploitability, rollback.
- `releaseGateVerdict` is `blocked` when any suite is `failed` or `blocked`.
- Exploitability checks are `blocked` when FND-033 reports unresolved high-severity change conflicts.
- `offlineHarnessOnly: true` on every document.

**Explicit non-decisions:** no live pen-test runners, no CI orchestration service, and no automatic promotion to production deploy.

## Consequences

- **Positive:** FND-034 engineering row closes at harness-reporting schema scope; downstream rows can reference stable suite kinds and gate verdicts.
- **Follow-up:** Executable harness orchestration remains owner-authorized platform work outside this exchange.