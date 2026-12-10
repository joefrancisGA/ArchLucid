> **Scope:** ADR 0108 — FND-002 versioned cross-product contracts (schema foundation).

> **Spine doc:** [`START_HERE.md`](../../START_HERE.md).

# ADR 0108: FND-002 versioned cross-product contracts

- **Status:** Accepted
- **Date:** 2026-12-10

## Context

[FND-001](0107-fnd-001-capability-ownership-bounded-contexts.md) accepted logical ownership contexts and invariants. Cross-product work still lacked machine-readable, semver-versioned messages at the ArchLucid ↔ SecureNow boundary. A November 2026 draft ([`docs/adr/FND-002-versioned-cross-product-contracts.md`](../../adr/FND-002-versioned-cross-product-contracts.md)) and a first schema (`architecture.snapshot.published` v1.0.0) existed, but the FND-001 handoff envelopes were incomplete and FND-002 remained on the active backlog.

Existing 1.0 DTOs and [`schemas/integration-events/catalog.json`](../../../schemas/integration-events/catalog.json) stay authoritative for live traffic. [`StrictSchemaVersionReader.cs`](../../../ArchLucid.Core/Json/StrictSchemaVersionReader.cs) accepts integer legacy versions only; semantic contract versions must not be routed through it without adapters.

## Decision

Adopt **schema-first, semver-versioned cross-product envelopes** under `schemas/cross-product/`, indexed by [`catalog.json`](../../../schemas/cross-product/catalog.json), with positive and negative JSON fixtures validated by `scripts/tests/test_fnd002_contract.py` and workflow [`.github/workflows/fnd002-contract-compatibility.yml`](../../../.github/workflows/fnd002-contract-compatibility.yml).

**v1.0.0 contract families (isolated, not wired to transport):**

| `contract` | Maps to FND-001 handoff |
| --- | --- |
| `architecture.snapshot.published` | ArchitectureSnapshotRef |
| `security.evidence.bound` | EvidenceRef |
| `security.finding.recorded` | FindingRef |
| `remediation.proposed` | RemediationProposal |
| `governance.decision.recorded` | GovernanceDecision |
| `remediation.verification.recorded` | VerificationOutcome |

**Compatibility policy (unchanged from draft FND-002):** reject unknown **major** `schemaVersion`; required fields are stable within a major; producers publish a known version; deprecation requires consumer inventory and contract tests before migration. JSON Schema validity is **necessary**, not sufficient, for operational use (see [`FND-001-015_INITIAL_INTEGRATION_REVIEW.md`](../FND-001-015_INITIAL_INTEGRATION_REVIEW.md)).

**Explicit non-decisions:** no producer/consumer wiring, no Service Bus topic binding, no autonomous execution enablement, no change to sealed historical records, and no claim that `tenantId` in JSON establishes tenancy without authenticated context.

## Trade-offs

**Gains:** Six aligned envelopes with shared envelope shape, catalog discoverability, and CI-isolated compatibility tests cheap enough to run on every schema PR.

**Sacrifices:** Duplicated envelope boilerplate per schema file (intentional isolation per contract); semantic versions coexist with integer `SchemaVersion` on legacy graph/finding DTOs until explicit adapters land; runtime authorization, digest verification, and cross-tenant rejection remain outside JSON Schema.

## Constraints

- [ADR 0107](0107-fnd-001-capability-ownership-bounded-contexts.md) invariants apply to any future producer.
- [ADR 0037](0037-tenant-isolation-without-rls-defense-in-depth.md) and [ADR 0082](0082-decision-grade-provenance-fail-closed.md) are not weakened.
- FND-005 owns canonical evidence verification adapters; this ADR does not duplicate FND-005 runtime trust.
- 1.0 release priority; merging schemas does not authorize live migration of existing APIs.

## Expected impact

**System.** Engineers have a single catalog for boundary contracts; SecureNow and Authority teams can negotiate payloads without inventing ad hoc JSON.

**Security.** Proposals and verification records remain data; governance decisions are typed separately from remediation proposals. Schema tests reject missing tenant fields and unknown properties at the message shell.

**Scalability / reliability / cost.** No additional hosts or messages; CI adds a small Python unittest job on schema changes only.

**Teams.** FND-003–015 rows stay independent; FND-005/FND-011 integration follows the staged plan in the FND-001–015 integration review.

## Consequences

- **Positive:** FND-002 engineering row may close; FND-001 FND-002 handoff satisfied for schema/fixture scope.
- **Negative:** Transport binding, adapter code, and adversarial tenant tests remain open.
- **Follow-up:** Wire read-only adapters (FND-011), evidence verification (FND-005), and authorization (FND-010) behind disabled-by-default gates before operational claims.