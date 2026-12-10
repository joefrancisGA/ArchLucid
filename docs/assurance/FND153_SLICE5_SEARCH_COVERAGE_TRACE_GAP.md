> **Scope:** Contributor — snapshot search-coverage receipts enrich FND-151 traces.

# FND-153 slice 5 — search coverage trace gap

## Scope delivered

- `AttackerSecurityStateSnapshotSearchCoverage` detects capped or identity-incomplete attack-path search rows (`PathsEmitted >= LimitValue`, or `IncompleteIdentityEvidence`).
- `AttackerSecurityStateTraceQueryService` appends `incomplete_local_view` when the path snapshot has such rows (deduped with projector path-confidence gaps).

## Still open

- Enriching traces loaded only through `AttackerSecurityStatePathAuthorityGateEvaluator.Evaluate` direct calls outside the query service.

## Verification

- `AttackerSecurityStateSnapshotSearchCoverageTests`
- `AttackerSecurityStateTraceQueryServiceTests`