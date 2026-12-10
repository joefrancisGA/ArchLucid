> **Scope:** ADR 0111 — FND-005 canonical security evidence record (schema foundation).

> **Spine doc:** [`START_HERE.md`](../../START_HERE.md).

# ADR 0111: FND-005 canonical security evidence record

- **Status:** Accepted
- **Date:** 2026-12-10

## Context

Cross-product evidence exchange needs a versioned record shape distinct from finding DTOs, release bundles, and integration events. A November 2026 draft ([`docs/adr/FND-005-canonical-security-evidence.md`](../../adr/FND-005-canonical-security-evidence.md)) and `schemas/evidence/canonical-record/1.0.0.schema.json` existed, with reference Python verifiers under `scripts/integration/fnd005_*`. FND-005 remained on the active backlog without an accepted ADR binding schema-only scope to trust boundaries in [`FND005_CANONICAL_ADAPTER_TRUST_BOUNDARY.md`](../FND005_CANONICAL_ADAPTER_TRUST_BOUNDARY.md).

**Preserve:** `Finding.cs` evidence refs, `INFRA_EVIDENCE_PLANE.md` provenance classes, and release evidence bundle schemas — none are replaced by this record.

## Decision

Accept **`schemas/evidence/canonical-record/1.0.0.schema.json`**, indexed by [`schemas/evidence/catalog.json`](../../../schemas/evidence/catalog.json), validated by `scripts/tests/test_fnd005_evidence_schema.py`.

Accept **inert reference modules** (`fnd005_evidence_verifier.py`, `fnd005_canonical_adapter.py`, `fnd005_signed_envelope.py`) and their unit tests as **non-production** illustrations of digest/signature, trusted producer scope, and replay reservation — exercised by `test_fnd005_*.py` and workflow [`.github/workflows/fnd005-evidence-compatibility.yml`](../../../.github/workflows/fnd005-evidence-compatibility.yml).

**Record rules (v1.0.0):** tenant and evidence UUIDs, source locator, capture time, enumerated `provenanceKind`, integrity digest, and `verificationStatus`; `verified` requires verification metadata per schema tests.

**Explicit non-decisions:** no active evidence store, no API persistence swap, no automatic promotion of `AiInference` or `HumanAssertion` to observed fact, and no replacement of FND-002 `security.evidence.bound` transport wiring.

## Trade-offs

**Gains:** Stable evidence document for adapters; CI rejects malformed records and exercises reference verifier negative controls.

**Sacrifices:** Schema validity does not prove byte-level digest match or tenant authorization at runtime until separately wired adapters enforce [`docs/architecture/FND_INTEGRATION_VERIFICATION_CHECKPOINT.md`](../FND_INTEGRATION_VERIFICATION_CHECKPOINT.md).

## Constraints

- Authenticated tenant isolation on every dereference when wired (future).
- Parent evidence references must not cross tenant boundaries.
- Preserve sealed historical bytes; no in-place rewrite of verified records.

## Expected impact

**Security.** Shape validation only in production until adapter merge; reference tests document tamper/replay rejection patterns.

**Reliability / cost.** Python reference code is stdlib/cryptography tests only; no new services in this closeout.

**Teams.** FND-010 authorization and FND-011 snapshot adapter consume evidence through future gated wiring, not this ADR alone.

## Consequences

- **Positive:** FND-005 engineering row closes at schema + reference verifier scope.
- **Negative:** Production evidence plane unchanged.
- **Follow-up:** Tenant-scoped storage adapters, trusted verifier keyring policy, and merge with `SecurityEvidencePath` per integration review.