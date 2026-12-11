> **Scope:** ADR 0153 — FND-048 secure secrets and connector credentials exchange (schema only).

# ADR 0153: FND-048 secure secrets and connector credentials

- **Status:** Accepted
- **Date:** 2026-12-11

## Context

Multi-tenant isolation verification (FND-047) may report **verification_gap** before cross-tenant controls are attested. The active backlog row **FND-048** asks for **secure secrets and connector credentials**: scoped short-lived tokens, rotation, vault isolation, and redaction.

This ADR closes **FND-048** at a read-only **secrets governance document** linked to FND-047 verification verdicts—without provisioning vaults, issuing tokens, or storing production secrets.

## Decision

Accept **`schemas/architecture/secure-secrets-connector-credentials/1.0.0.schema.json`**, catalog record `architecture.secure-secrets-connector-credentials`, and reference assembly in `scripts/integration/fnd048_secure_secrets_connector_credentials.py`.

**Governance rules (v1.0.0):**

- `credentialPolicies` declare TTL ceilings and rotation requirements per scope.
- `connectorCredentialBindings` map connectors to secret kinds and vault isolation tiers.
- `governance_gap` when isolation verification is `verification_gap`.
- `governance_ready` when isolation verification is `verification_plan_ready`.
- `scopedCredentialPlanningOnly: true` on every document.

**Explicit non-decisions:** no Key Vault provisioning, no secret material exchange, and no runtime token minting.

## Consequences

- **Positive:** FND-048 engineering row closes at credential-policy schema scope; event-bus durability rows can reference stable governance verdict enums.
- **Follow-up:** Vault integration and rotation automation remain platform work outside this exchange.