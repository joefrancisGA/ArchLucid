> **Scope:** Contributor — projector emits `incomplete_local_view` from stored path confidence.

# FND-153 slice 4 — path confidence coverage gap

## Scope delivered

- `AttackerSecurityStateTraceProjector` adds `incomplete_local_view` when `SecurityEvidencePathRecord.PathConfidenceBand` is not `Confirmed`.

## Still open

- Correlating search-coverage receipts (`SecurityEvidencePathSearchCoverageRecord`) per path id.

## Verification

- `AttackerSecurityStateTraceProjectorTests`