> **Scope:** ADR 0119 — FND-013 Aspects measurement ledger exchange (schema plus the already shipped observed subset).

> **Spine doc:** [`START_HERE.md`](../../START_HERE.md).

# ADR 0119: FND-013 Aspects measurement ledger exchange

- **Status:** Accepted
- **Date:** 2026-12-10

## Context

`scripts/aspects_review_evidence.py` records verified review spans. It warns that path/blob unions are not cross-revision content-lineage deduplication. The November 2026 draft ([`docs/adr/FND-013-aspects-measurement-ledger.md`](../../adr/FND-013-aspects-measurement-ledger.md)), `schemas/aspects/measurement-ledger/1.0.0.schema.json`, and the density snapshot scripts already describe an observed subset. Historical workbook reconciliation and global unique LOC remain incomplete.

## Decision

Accept the ledger schema, indexed by [`schemas/aspects/catalog.json`](../../../schemas/aspects/catalog.json), validated by `scripts/tests/test_fnd013_aspects_ledger.py`.

**Record rules (v1.0.0):** pinned window, ledger provenance, path/blob line counts, defect and fix counts, and density. A zero denominator requires null density. `provisional` and `unavailable` are valid. The contract does not invent missing history.

**Also already on master, unchanged by this acceptance:** `scripts/aspects_density_snapshot.py` and the manual density snapshot workflow. They are an observed subset, not a full historical series.

**Explicit non-decisions:** no claim of globally deduplicated LOC, no automatic Aspects CI on every check-in beyond the existing evidence gate, no fabricated workbook backfill.

## Trade-offs

Accepting the envelope makes the honesty rules reviewable. The cost is that `uniquePathBlobLines` can still over-count across blobs. Calling that number repository-unique LOC would be a false closeout.

## Constraints

- Confirmed defects need stable reviewed identifiers.
- A merged pull request is not a verified fix.
- Prior and delta need comparable windows.
- `aspects-evidence-reconciliation.yml` stays manual.

## Expected impact

**System.** Schema and the existing snapshot script stay the measurement surface.

**Security.** No production tenant data path. Ledger refs are not review evidence by themselves.

**Operations.** Density artifacts remain opt-in snapshots.

**Cost.** No new always-on Aspects job in this slice.

**Reliability.** Zero-denominator density must be null. Incomparable deltas stay rejected by the existing snapshot script.

**Teams.** Test Aspects reviewers keep the current ledger. Full historical reconciliation is still separate work.

## Consequences

- **Positive:** FND-013 engineering row closes at the ledger schema and observed subset already shipped.
- **Negative:** Cross-revision unique LOC is still not claimed.
- **Follow-up:** Row-level historical reconciliation before any global uniqueness claim.
