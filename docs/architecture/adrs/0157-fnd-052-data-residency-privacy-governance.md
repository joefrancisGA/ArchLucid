> **Scope:** ADR 0157 — FND-052 data residency and privacy governance exchange (schema only).

# ADR 0157: FND-052 data residency and privacy governance

- **Status:** Accepted
- **Date:** 2026-12-11

## Context

Disaster recovery and kill-switch planning (FND-051) may report **recovery_gap** before fail-safe controls are plan-ready. The active backlog row **FND-052** asks for **data residency and privacy governance**: retention, deletion, minimization, regional routing, and compliance attestation.

This ADR closes **FND-052** at a read-only **privacy policy document** linked to FND-051 recovery verdicts—without executing deletion jobs, regional failover, or live compliance certification.

## Decision

Accept **`schemas/architecture/data-residency-privacy-governance/1.0.0.schema.json`**, catalog record `architecture.data-residency-privacy-governance`, and reference assembly in `scripts/integration/fnd052_data_residency_privacy_governance.py`.

**Governance rules (v1.0.0):**

- `privacyPolicies` declare retention, deletion, minimization, regional routing, and compliance attestation scopes.
- `residency_gap` when disaster recovery is `recovery_gap`.
- `residency_governance_ready` when disaster recovery is `recovery_plan_ready`.
- `dataResidencyPrivacyGovernancePlanningOnly: true` on every document.

**Explicit non-decisions:** no automated erasure workflows, no cross-border data movement, and no regulatory attestation issuance.

## Consequences

- **Positive:** FND-052 engineering row closes at residency-governance schema scope; connector-permission rows can reference stable residency verdict enums.
- **Follow-up:** Live DSR automation and regional enforcement remain platform work outside this exchange.