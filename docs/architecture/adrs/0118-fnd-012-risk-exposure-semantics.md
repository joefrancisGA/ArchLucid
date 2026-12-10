> **Scope:** ADR 0118 — FND-012 risk and exposure description (schema only).

> **Spine doc:** [`START_HERE.md`](../../START_HERE.md).

# ADR 0118: FND-012 risk and exposure description

- **Status:** Accepted
- **Date:** 2026-12-10

## Context

IE-15 already ranks remediation with tenant-configurable weights. SecureNow reachability distinguishes observed, intended, and unverified paths. The November 2026 draft ([`docs/adr/FND-012-risk-exposure-semantics.md`](../../adr/FND-012-risk-exposure-semantics.md)) and `schemas/risk/exposure-semantics/1.0.0.schema.json` defined independent dimensions without a composite score.

## Decision

Accept **`schemas/risk/exposure-semantics/1.0.0.schema.json`**, indexed by [`schemas/risk/catalog.json`](../../../schemas/risk/catalog.json), validated by `scripts/tests/test_fnd012_risk_semantics.py`.

**Record rules (v1.0.0):** exploitability, reachability, criticality, blast radius, ordinal uncertainty, and evidence grade are separate. Unknown and insufficient evidence are valid. The schema does not invent a probability or a single risk number. A risk description is not permission to remediate.

**Explicit non-decisions:** no change to IE-15 weights or customer ranking APIs. Intended reachability is not observed traffic.

## Trade-offs

Separate dimensions avoid a false composite score. Callers must not average them later and call the average the contract. Replacing IE-15 in this closeout would change live ranking.

## Constraints

- IE-15 remains the authoritative prioritization implementation.
- Evidence references are not proof until a trusted reader checks tenant and snapshot scope.
- AI narration cannot upgrade a dimension to observed fact.
- No data-exfiltration claim without data-plane evidence, and this schema does not add that evidence.

## Expected impact

**System.** One accepted description shape. Scoring code is unchanged.

**Security.** Invented numeric precision and collapsed reachability values fail the existing contract tests.

**Operations.** Ranked APIs stay on IE-15.

**Cost.** Schema tests only. No rescoring job.

**Reliability.** Unknown criticality does not erase a separate technical exposure field.

**Teams.** Calibration of band mappings stays a later slice.

## Consequences

- **Positive:** FND-012 engineering row closes at the description schema.
- **Negative:** Live ranking is not migrated onto this document.
- **Follow-up:** Adapters to IE-15 factors only under a later authorized slice.
