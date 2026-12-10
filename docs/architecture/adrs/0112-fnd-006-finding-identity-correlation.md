> **Scope:** ADR 0112 — FND-006 finding identity correlation record (additive schema).

> **Spine doc:** [`START_HERE.md`](../../START_HERE.md).

# ADR 0112: FND-006 finding identity and correlation record

- **Status:** Accepted
- **Date:** 2026-12-10

## Context

Accepted [ADR 0063](0063-cross-review-finding-identity.md) governs run-scoped `findingId`, policy/fingerprint correlation, and fuzzy `possible-match` behavior in production normalizers. FND-006 on the active backlog requested a cross-product correlation **document** without changing live deduplication. A November 2026 draft ([`docs/adr/FND-006-finding-identity-deduplication.md`](../../adr/FND-006-finding-identity-deduplication.md)) and `schemas/findings/identity-correlation/1.0.0.schema.json` existed; policy-rule casing seams between application and decisioning key producers remain **unchanged** by this closeout.

## Decision

Accept **`schemas/findings/identity-correlation/1.0.0.schema.json`**, indexed by [`schemas/findings/catalog.json`](../../../schemas/findings/catalog.json), validated by `scripts/tests/test_fnd006_finding_identity.py` and [`.github/workflows/fnd006-finding-identity.yml`](../../../.github/workflows/fnd006-finding-identity.yml) (PR/push path triggers).

**Record rules (v1.0.0):**

- Correlation record is **additive**; it does not replace run-scoped `FindingId`.
- `fuzzy` correlation must use `possible-match` confidence; cannot claim `deterministic`.
- Policy-rule fingerprint method requires `policyRuleId` and `fingerprintAlgorithm`.

**Explicit non-decisions:** no change to `NormalizedFindingFingerprintNormalizer`, `FindingSnapshotMergeKey`, or V2 canonical key rollout (FND-062); no automatic transfer of governance dispositions across runs; no cross-tenant deduplication.

## Trade-offs

**Gains:** Stable wire shape for correlation exports and downstream analytics before runtime adapters land.

**Sacrifices:** Schema does not authenticate tenant or asset scope; identical normalized text is not proof of same root cause.

## Constraints

- Align with ADR 0063 invariants: tenant from caller auth, fuzzy never authoritative, lifecycle transitions need evidence.
- Reconcile policy-rule normalization only via future compatibility tests — not in this PR scope.

## Expected impact

**System.** Documentation and CI for correlation records; production merge keys unchanged.

**Security.** Prevents schema documents from marking fuzzy matches as deterministic.

**Teams.** FND-012 exposure semantics and Aspects metrics reference correlation docs; runtime integration remains backlog.

## Consequences

- **Positive:** FND-006 engineering row closes at additive schema scope.
- **Negative:** Observed V1/V2 key producer seam documented in draft ADR remains.
- **Follow-up:** DTO adapters, collision tests, and authorized V2 comparison cohort before changing merge behavior.