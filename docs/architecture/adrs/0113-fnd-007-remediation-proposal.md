> **Scope:** ADR 0113 — FND-007 typed remediation proposal (schema only).

> **Spine doc:** [`START_HERE.md`](../../START_HERE.md).

# ADR 0113: FND-007 typed remediation proposal

- **Status:** Accepted
- **Date:** 2026-12-10

## Context

IE-13 (`docs/library/REMEDIATION_INSTANCE_WORKFLOW.md`) already owns approved patterns, fail-closed preflight, and instance state. A November 2026 draft ([`docs/adr/FND-007-remediation-proposal.md`](../../adr/FND-007-remediation-proposal.md)) and `schemas/remediation/proposal/1.0.0.schema.json` defined a proposal envelope that cannot claim execution. FND-007 on the active backlog asked for typed changes, preconditions, blast radius, expected outcome, and rollback. That shape is already on master and is used as an inert document by SecureNow machine-baseline planning. This acceptance does not add an execution path.

## Decision

Accept **`schemas/remediation/proposal/1.0.0.schema.json`**, indexed by [`schemas/remediation/catalog.json`](../../../schemas/remediation/catalog.json), validated by `scripts/tests/test_fnd007_remediation_proposal.py` and [`.github/workflows/fnd007-remediation-proposal.yml`](../../../.github/workflows/fnd007-remediation-proposal.yml).

**Record rules (v1.0.0):**

- `proposalStatus` is fixed to `proposed`. Extra execution fields such as `executeNow` are rejected.
- A proposal must name finding and evidence references, a typed `changeType`, affected resources, preconditions, blast radius, expected outcome, rollback plan, and verification plan.
- `unknown` blast radius and `not-yet-defined` rollback remain explicit. They do not authorize later automatic execution.
- A schema-valid proposal does not approve a change, create an IE-13 instance, or mutate customer Azure.

**Explicit non-decisions:** no DTO adapter onto remediation pattern or instance types; no authorization or lifecycle tests that execute a change; no wiring to FND-008 verification outcomes or FND-009 audit correlation; no Terraform apply or ARM write.

## Trade-offs

Accepting the existing schema closes the backlog row without a second contract. The cost is that producers can emit a well-formed proposal that still has an unknown blast radius or an untested rollback plan. Callers must keep treating those values as blockers. Waiting for full IE-13 adapters would leave a shipped contract marked unimplemented and invite a parallel proposal type.

## Constraints

- IE-11 match classes and IE-13 preflight, exception, and approval gates stay authoritative.
- Tenant and resource context come from the authenticated caller, not from the envelope.
- Evidence references require trusted resolution. A nonempty string is not provenance.
- Direct customer Azure mutation stays prohibited by the infra evidence plane.
- This slice does not introduce a 2.0 runtime module or a new database table.

## Expected impact

**System.** CI and the catalog pin one proposal shape. Production remediation instances and pattern execution are unchanged.

**Security.** Documents cannot self-approve or self-attest execution. Unknown blast radius and undefined rollback stay visible instead of defaulting to safe.

**Operations.** Operators keep using IE-13 for approval and execution. Proposal JSON is an exchange record only.

**Cost.** Schema checks run on path-filtered CI. No extra hosted remediation workers or Azure write permissions.

**Reliability.** Invalid executed or rollback-free documents fail schema validation. Runtime ordering and independent verification remain future adapter work.

**Teams.** Planning code that already emits inert FND-007 proposals keeps that contract. FND-008 and FND-009 stay separate rows.

## Consequences

- **Positive:** FND-007 engineering row closes at the proposal-only schema scope.
- **Negative:** Pattern and instance adapters, authorization tests, and audit correlation are still absent.
- **Follow-up:** Map DTOs only under a later authorized slice, then connect verification outcomes (FND-008) and audit correlation (FND-009).
