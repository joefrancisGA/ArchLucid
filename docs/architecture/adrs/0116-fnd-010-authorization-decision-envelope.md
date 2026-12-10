> **Scope:** ADR 0116 — FND-010 authorization decision envelope (schema only).

> **Spine doc:** [`START_HERE.md`](../../START_HERE.md).

# ADR 0116: FND-010 authorization decision envelope

- **Status:** Accepted
- **Date:** 2026-12-10

## Context

ASP.NET Core policies in `ArchLucidPolicies` and IE-13 preflight already authorize 1.0 actions. The November 2026 draft ([`docs/adr/FND-010-authorization-policy-interface.md`](../../adr/FND-010-authorization-policy-interface.md)) and `schemas/authorization/decision/1.0.0.schema.json` defined a decision envelope for a future policy integration. A syntactically valid `allow` is not a policy decision.

## Decision

Accept **`schemas/authorization/decision/1.0.0.schema.json`**, indexed by [`schemas/authorization/catalog.json`](../../../schemas/authorization/catalog.json), validated by `scripts/tests/test_fnd010_authorization_decision.py`.

**Record rules (v1.0.0):** the envelope names actor, tenant scope, requested action, allow or deny, approval class, policy version, evaluation time, and reasons. An allowed remediation approval or execution decision must reference at least one approval and an approval class. The schema does not enforce the decision.

**Explicit non-decisions:** no new PDP, no change to ASP.NET Core handlers, no customer Azure mutation. Reference scripts under `scripts/integration/fnd010_*.py` are not this acceptance and are not production enforcement.

## Trade-offs

One envelope gives later adapters a stable deny-by-default shape. The cost is that callers can forge `allow` until a server-side PDP exists. Shipping a PDP in this closeout would change 1.0 authorization, which this row does not authorize.

## Constraints

- Existing 1.0 policies and IE-13 preflight stay authoritative.
- Cross-tenant authority is not implied by tenant admin.
- Approval arrays are metadata until a trusted checker verifies signature, scope, expiry, revocation, and separation of duties.
- Default deny on missing or stale evaluation remains a future PDP rule, not a schema rule.

## Expected impact

**System.** Decision JSON has one accepted shape. Request authorization behavior is unchanged.

**Security.** Execute-without-approval documents fail schema validation. Valid `allow` JSON still must not be trusted.

**Operations.** Operators keep current role checks. No new approval console.

**Cost.** Schema tests only. No new policy engine host.

**Reliability.** Malformed decisions fail validation. Stale decisions are not detected here.

**Teams.** Share-authorization and checkpoint work already tracked elsewhere stays on those workflows.

## Consequences

- **Positive:** FND-010 engineering row closes at the decision-envelope schema.
- **Negative:** Production enforcement is unchanged and still required before any 2.0 policy switch.
- **Follow-up:** Map current handlers and add negative tenant tests only under a later authorized slice.
