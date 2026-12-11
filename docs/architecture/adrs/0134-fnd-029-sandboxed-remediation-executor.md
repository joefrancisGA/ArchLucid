> **Scope:** ADR 0134 — FND-029 sandboxed remediation executor exchange (schema only).

# ADR 0134: FND-029 sandboxed remediation executor

- **Status:** Accepted
- **Date:** 2026-12-11

## Context

FND-028 delivers parameterized remediation templates with validated bindings. The active backlog row **FND-029** asks for a **sandboxed remediation executor** with isolated staging execution, network restrictions, and explicit approvals.

This ADR closes **FND-029** at a read-only **executor envelope** that declares sandbox profiles, approval policies, approval records, and per-intent gate status against FND-028 bindings—without provisioning environments, enforcing network ACLs, or applying changes.

## Decision

Accept **`schemas/architecture/sandboxed-remediation-executor/1.0.0.schema.json`**, catalog record `architecture.sandboxed-remediation-executor`, and reference gate evaluation in `scripts/integration/fnd029_sandboxed_remediation_executor.py`.

**Envelope rules (v1.0.0):**

- `sandboxProfiles` declare `isolationLevel`, `networkRestrictions`, and `maxDurationMinutes`.
- `approvalPolicies` declare `requiredApproverRoles`, `minApprovals`, and `separationOfDutyGroup`.
- `executionIntents` bind `templateBindingId`, `sandboxProfileId`, and `approvalPolicyIds` with computed `gateStatus`.
- `sandboxOnly` and `liveExecution` are contract flags (`true` / `false`) marking non-production staging intent.

**Explicit non-decisions:** no Azure staging subscription provisioning, no NSG or firewall enforcement, no autonomous controller (FND-030), and no production remediation apply.

## Consequences

- **Positive:** FND-029 engineering row closes at executor-envelope schema scope; FND-030 controller can reference `ready_for_sandbox` intents.
- **Follow-up:** Owner-authorized staging cohorts and live isolation proof remain GTM / ops decisions outside this exchange.