> **Scope:** Contributor — snapshot search-coverage receipts enrich FND-151 traces.

# FND-153 slice 5 — search coverage trace gap

## Scope delivered

- `AttackerSecurityStateSnapshotSearchCoverage` detects capped or identity-incomplete attack-path search rows (`PathsEmitted >= LimitValue`, or `IncompleteIdentityEvidence`).
- `AttackerSecurityStateTraceQueryService` appends `incomplete_local_view` when the path snapshot has such rows (deduped with projector path-confidence gaps).

## Still open

- None for shared trace assembly; all FND-155 resolver entry points pass snapshot search-coverage rows.

## Verification

- `AttackerSecurityStateSnapshotSearchCoverageTests`
- `AttackerSecurityStateTraceQueryServiceTests`