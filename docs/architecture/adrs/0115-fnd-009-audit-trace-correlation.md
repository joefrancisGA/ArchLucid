> **Scope:** ADR 0115 — FND-009 defense-trace correlation projection (schema only).

> **Spine doc:** [`START_HERE.md`](../../START_HERE.md).

# ADR 0115: FND-009 defense-trace correlation projection

- **Status:** Accepted
- **Date:** 2026-12-10

## Context

`dbo.AuditEvents` is the durable audit store, with append-only application-role protections that elevated principals can bypass. The November 2026 draft ([`docs/adr/FND-009-audit-trace-correlation.md`](../../adr/FND-009-audit-trace-correlation.md)) and `schemas/audit/defense-trace/1.0.0.schema.json` defined a projection that links existing events. It does not replace `AuditEvents`.

## Decision

Accept **`schemas/audit/defense-trace/1.0.0.schema.json`**, indexed by [`schemas/audit/catalog.json`](../../../schemas/audit/catalog.json), validated by `scripts/tests/test_fnd009_audit_correlation.py`.

**Record rules (v1.0.0):** each entry names tenant, correlation token, actor, stage, and subject references. An approval stage requires an explicit decision. Absence of an approval entry is not approval. The projection does not claim a proposal was executed.

**Explicit non-decisions:** no new audit table, no proof that a referenced `EventId` exists, no cross-tenant chain, no execution authority.

## Trade-offs

A projection schema lets later adapters share one shape. Accepting it does not make identifier chains tamper-evident. Waiting for a full SQL projection would leave a finished contract marked open.

## Constraints

- `dbo.AuditEvents` and `IAuditRepository.AppendAsync` stay authoritative.
- Tenant, actor, and previous-event links must be checked against trusted rows.
- Denied, expired, or revoked approvals never authorize execution.
- Do not claim universal SQL immutability.

## Expected impact

**System.** Schema CI only. Audit write paths are unchanged.

**Security.** Approval-stage documents without a decision fail validation. A valid chain is still not authorization.

**Operations.** Investigators keep querying `AuditEvents`. This file is a correlation envelope.

**Cost.** No extra audit storage or index in this slice.

**Reliability.** Missing actor or tenant fails schema validation. Chronology is not checked here.

**Teams.** FND-007 and FND-008 records can be cited later. This ADR does not join them in production.

## Consequences

- **Positive:** FND-009 engineering row closes at the projection schema.
- **Negative:** Runtime resolution, cycle detection, and durable projection storage remain future work.
- **Follow-up:** A trusted projector under a later authorized slice.
