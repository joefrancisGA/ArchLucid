> **Scope:** ADR 0158 — FND-053 customer onboarding and connector permissions exchange (schema only).

# ADR 0158: FND-053 customer onboarding and connector permissions

- **Status:** Accepted
- **Date:** 2026-12-11

## Context

Data residency and privacy governance (FND-052) may report **residency_gap** before regional routing policies are governance-ready. The active backlog row **FND-053** asks for **customer onboarding and connector permissions**: least-privilege read-only bootstrap, consent capture, and scope validation.

This ADR closes **FND-053** at a read-only **connector permission document** linked to FND-052 residency verdicts—without provisioning OAuth apps, live connectors, or tenant consent UI.

## Decision

Accept **`schemas/architecture/customer-onboarding-connector-permissions/1.0.0.schema.json`**, catalog record `architecture.customer-onboarding-connector-permissions`, and reference assembly in `scripts/integration/fnd053_customer_onboarding_connector_permissions.py`.

**Onboarding rules (v1.0.0):**

- `connectorPermissions` declare bootstrap, consent, validation, and least-privilege patterns.
- `onboarding_gap` when residency is `residency_gap`.
- `onboarding_plan_ready` when residency is `residency_governance_ready`.
- `customerOnboardingConnectorPermissionsPlanningOnly: true` on every document.

**Explicit non-decisions:** no Entra app registration automation, no connector secret issuance, and no production consent redirects.

## Consequences

- **Positive:** FND-053 engineering row closes at onboarding-permission schema scope; free-tier isolation rows can reference stable onboarding verdict enums.
- **Follow-up:** Live connector bootstrap and consent flows remain product work outside this exchange.