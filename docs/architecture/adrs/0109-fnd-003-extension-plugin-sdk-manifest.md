> **Scope:** ADR 0109 — FND-003 extension and plugin SDK manifest (schema foundation).

> **Spine doc:** [`START_HERE.md`](../../START_HERE.md).

# ADR 0109: FND-003 extension and plugin SDK manifest

- **Status:** Accepted
- **Date:** 2026-12-10

## Context

[FND-001](0107-fnd-001-capability-ownership-bounded-contexts.md) forbids treating extension metadata as execution authority. [ADR 0108](0108-fnd-002-versioned-cross-product-contracts.md) defines cross-product envelopes; extensions are a separate discovery surface. A November 2026 draft ([`docs/adr/FND-003-extension-plugin-sdk-contracts.md`](../../adr/FND-003-extension-plugin-sdk-contracts.md)) and `schemas/extensions/manifest/1.0.0.schema.json` existed, but FND-003 remained on the active backlog and no accepted ADR tied the manifest to **INV-006** (no production plugin loader).

Existing custom-agent guides and integration-event catalogs stay authoritative for 1.0 behavior. This ADR does not replace `Finding.cs`, handler registration, or [`replaceable-unit-registry.v1.json`](../data/replaceable-unit-registry.v1.json), which explicitly excludes a plugin loader.

## Decision

Accept a **versioned, disabled-only extension manifest** at `schemas/extensions/manifest/1.0.0.schema.json`, indexed by [`schemas/extensions/catalog.json`](../../../schemas/extensions/catalog.json), validated by `scripts/tests/test_fnd003_manifest_contract.py`.

**Manifest rules (v1.0.0):**

- `executionMode` must be **`disabled`** — manifests that request enabled execution fail schema validation.
- Capabilities are limited to read/propose surfaces (`architecture.read`, `finding.propose`, `remediation.propose`, `verification.propose`); permissions are a separate enumerated allowlist.
- Unknown major `manifestVersion`, unapproved permissions, and unknown properties are rejected by schema tests.

**Explicit non-decisions:** no dynamic assembly load, no signature verification, no quota enforcement, no administrator grant UI, and no wiring of manifest discovery into [`ArchLucid.Host.Composition`](../../../ArchLucid.Host.Composition). Production registration remains **INV-006** only.

## Trade-offs

**Gains:** Third-party and internal extensions can be described consistently before runtime work; CI can reject manifests that imply autonomous execution at the document layer.

**Sacrifices:** Manifest validity does not prove publisher authenticity, tenant authorization, or safe output; those require later gated implementations listed in the draft FND-003 ADR.

## Constraints

- Preserve existing custom-agent and finding-engine documentation contracts.
- Extension outputs must validate against FND-002 envelopes when exchanged across products; manifests alone do not grant cross-product writes.
- 1.0 release priority; merging this schema does not authorize a plugin marketplace or production extension host.

## Expected impact

**System.** A single manifest schema for metadata-only discovery; host teams can design grant and revocation flows against a stable document.

**Security.** Schema forces `executionMode=disabled` and rejects permission strings outside the allowlist; kill switches and tenant grants remain future work.

**Scalability / reliability / cost.** No new processes; small JSON Schema CI job on manifest changes.

**Teams.** FND-004 experimental gate and FND-005 evidence verification remain separate rows; do not conflate manifest admission with feature enablement.

## Consequences

- **Positive:** FND-003 engineering row may close at the schema/fixture scope.
- **Negative:** Runtime SDK, signature verification, and worker isolation remain unimplemented.
- **Follow-up:** Host discovery interface, digest/signature checks, and quota-enforced workers — each a separate authorized implementation.