> **Scope:** ADR 0114 — FND-008 independent verification outcome (schema only).

> **Spine doc:** [`START_HERE.md`](../../START_HERE.md).

# ADR 0114: FND-008 independent verification outcome

- **Status:** Accepted
- **Date:** 2026-12-10

## Context

IE-13 already distinguishes executed from verified. A November 2026 draft ([`docs/adr/FND-008-verification-outcome.md`](../../adr/FND-008-verification-outcome.md)) and `schemas/remediation/verification-outcome/1.0.0.schema.json` defined an outcome record. The active backlog still listed that contract as unimplemented. This acceptance does not add a runtime verifier.

## Decision

Accept **`schemas/remediation/verification-outcome/1.0.0.schema.json`**, indexed by [`schemas/remediation/catalog.json`](../../../schemas/remediation/catalog.json), validated by `scripts/tests/test_fnd008_verification_outcome.py`.

**Record rules (v1.0.0):** `passed` requires every check `passed` and zero regressions. `inconclusive` is valid. Evidence references are required. A passing document is not an authorization, deployment proof, or auditor conclusion.

**Explicit non-decisions:** no snapshot ordering check, no independent-verifier identity proof, no IE-13 state transition, no customer Azure mutation.

## Trade-offs

Closing on the existing schema avoids a second outcome type. The cost is that a well-formed `passed` record can still name a later snapshot that is not actually later, or a verifier who is not independent. Those checks stay in a future adapter.

## Constraints

- JSON Schema checks shape and the passed/regression consistency rule only.
- Tenant, proposal, instance, execution, and evidence references must be resolved by a trusted caller.
- Do not infer `passed` from execution success or advisory Terraform output.
- Unknown residual risk stays explicit.

## Expected impact

**System.** CI pins the outcome shape. IE-13 verification state is unchanged.

**Security.** Failed checks and regressions cannot be labeled `passed` by this schema. The document still cannot prove authenticity.

**Operations.** Analysts keep the existing handoff. This record is an exchange document only.

**Cost.** Path-filtered schema tests only. No new verifier service.

**Reliability.** Invalid passed documents fail validation. Time ordering is not enforced here.

**Teams.** FND-009 correlation can cite this record later. It does not write the audit log.

## Consequences

- **Positive:** FND-008 engineering row closes at schema scope.
- **Negative:** Signed provenance and IE-13 adapters remain absent.
- **Follow-up:** Runtime checks against stored snapshots under a later authorized slice.
