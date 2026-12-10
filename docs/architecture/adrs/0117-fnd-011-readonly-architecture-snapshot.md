> **Scope:** ADR 0117 — FND-011 read-only architecture snapshot exchange (schema only).

> **Spine doc:** [`START_HERE.md`](../../START_HERE.md).

# ADR 0117: FND-011 read-only architecture snapshot exchange

- **Status:** Accepted
- **Date:** 2026-12-10

## Context

Graph snapshots already have a persisted model and `GET snapshot` on the planning API. The November 2026 draft ([`docs/adr/FND-011-readonly-architecture-snapshot.md`](../../adr/FND-011-readonly-architecture-snapshot.md)) and `schemas/architecture/read-only-snapshot/1.0.0.schema.json` defined an exchange response. `readOnly=true` describes the contract. It is not authorization. No new HTTP route is added here.

## Decision

Accept **`schemas/architecture/read-only-snapshot/1.0.0.schema.json`**, indexed by [`schemas/architecture/catalog.json`](../../../schemas/architecture/catalog.json), validated by `scripts/tests/test_fnd011_readonly_snapshot.py`.

**Record rules (v1.0.0):** semantic version 1.0.0, original integer graph version, scope identifiers, freshness, lineage, nodes, and edges. Writes are rejected by schema. Freshness may be `unknown`.

**Explicit non-decisions:** no second graph store, no bypass of sealed-manifest guards, no new public endpoint. `scripts/integration/fnd011_snapshot_adapter.py` remains a reference projection, not a production route.

## Trade-offs

Accepting the exchange schema lets SecureNow-shaped readers share one document. The cost is that scope fields in the document are not proof of the caller's tenant. A new API in this closeout would duplicate `GET snapshot`.

## Constraints

- Existing scoped graph reads and 413/pagination limits stay in force.
- Tenant scope for any future adapter comes from authentication, not from the body.
- Missing provenance stays visible.
- No remediation authority on this document.

## Expected impact

**System.** Schema CI pins the exchange shape. Planning snapshot HTTP is unchanged.

**Security.** Write-enabled documents fail validation. Read authorization is unchanged.

**Operations.** Operators keep the current snapshot API.

**Cost.** No extra graph store or unbounded export.

**Reliability.** Unknown freshness is allowed and must not be treated as fresh.

**Teams.** Adapter and OpenAPI workflows already in the repo stay separate from this acceptance.

## Consequences

- **Positive:** FND-011 engineering row closes at the exchange schema.
- **Negative:** Tenant-denial and pagination proof for a new route are not claimed.
- **Follow-up:** A read-only adapter around existing graph services only if a later slice authorizes a new consumer.
