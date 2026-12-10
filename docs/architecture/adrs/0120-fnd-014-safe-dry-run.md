> **Scope:** ADR 0120 — FND-014 safe dry-run exchange (schema only).

> **Spine doc:** [`START_HERE.md`](../../START_HERE.md).

# ADR 0120: FND-014 safe dry-run exchange

- **Status:** Accepted
- **Date:** 2026-12-10

## Context

IE-13 already emits advisory remediation artifacts without cloud writes. The November 2026 draft ([`docs/adr/FND-014-safe-dry-run.md`](../../adr/FND-014-safe-dry-run.md)) and `schemas/operations/safe-dry-run/1.0.0.schema.json` defined an exchange contract. A schema label cannot stop a process from writing.

## Decision

Accept **`schemas/operations/safe-dry-run/1.0.0.schema.json`**, indexed by [`schemas/operations/catalog.json`](../../../schemas/operations/catalog.json), validated by `scripts/tests/test_fnd014_safe_dry_run.py`.

**Record rules (v1.0.0):** the document describes a simulated plan and required environment capabilities. It cannot self-authorize. It is isolated from 1.0 execution and deployment paths.

**Explicit non-decisions:** no runtime sandbox, no denial of outbound credentials in production hosts. `scripts/integration/fnd014_isolated_dry_run.py` is an in-memory reference simulator, not a customer-environment control.

## Trade-offs

The schema gives simulators one document shape. Accepting it does not create a sandbox. Building that sandbox here would be a new execution plane, which the draft excluded.

## Constraints

- IE-13 advisory execution remains the 1.0 path.
- A future sandbox must deny mutation credentials, filesystem and network writes, and unintended subprocess or API calls, then show that with tests.
- Plans do not approve themselves.

## Expected impact

**System.** Schema CI only. Deployment pipelines are unchanged.

**Security.** The schema does not grant write access. It also does not prevent writes.

**Operations.** No new dry-run worker.

**Cost.** No sandbox hosts in this slice.

**Reliability.** Invalid documents fail schema tests. Side-effect freedom is not proven here.

**Teams.** FND-015 rollback planning may call the reference simulator. That call is not production rollout.

## Consequences

- **Positive:** FND-014 engineering row closes at the exchange schema.
- **Negative:** No production sandbox is claimed.
- **Follow-up:** A real adapter only after execution-boundary mapping and an independent security review.
