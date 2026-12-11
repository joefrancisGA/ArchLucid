> **Scope:** ADR 0130 — FND-025 threat intelligence adapter contract exchange (schema only).

# ADR 0130: FND-025 threat intelligence adapter contracts

- **Status:** Accepted
- **Date:** 2026-12-11

## Context

FND-016 through FND-024 establish topology, temporal, control, sensitivity, identity (when merged), and discovery schedule exchanges. The active backlog row **FND-025** asks for threat intelligence adapter contracts covering provenance, licensing, staleness, and indicator validation.

Production consumption of commercial or government threat feeds often requires license review, attribution, and redistribution constraints that must not be implied by engineering fixtures alone. This ADR closes **FND-025** at a read-only **adapter contract** exchange that documents feed metadata, license flags, staleness policy, and validated indicators without calling live feeds or shipping enforcement in product APIs.

## Decision

Accept **`schemas/architecture/threat-intelligence-adapter-contract/1.0.0.schema.json`**, catalog record `architecture.threat-intelligence-adapter-contract`, and reference validators in `scripts/integration/fnd025_threat_intelligence_adapter_contract.py`.

**Contract rules (v1.0.0):**

- `feedAdapters` declare `providerKind`, `license`, `provenance`, and `stalenessPolicy`.
- `indicators` bind to an `adapterId` with `indicatorKind`, `value`, `validationStatus`, and `stalenessStatus`.
- Reference enrichment applies format checks, license redistribution rejection, and staleness rejection when configured.
- `offline_fixture` adapters are valid for engineering without live feed credentials.
- Documents are `readOnly=true` contract artifacts.

**Explicit non-decisions:** no live STIX/TAXII connectors, no automatic IOC blocking, no buyer-facing redistribution of licensed feeds without owner legal review.

## Consequences

- **Positive:** FND-025 engineering row closes at adapter-contract schema scope; FND-026 hypothesis engine can reference validated indicator sets.
- **Follow-up:** Licensed production feed onboarding remains an owner/GTM and legal decision, not implied by fixture acceptance tests.