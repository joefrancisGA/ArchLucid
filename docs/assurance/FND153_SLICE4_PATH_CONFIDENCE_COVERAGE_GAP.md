> **Scope:** Contributor — projector emits `incomplete_local_view` from stored path confidence.

# FND-153 slice 4 — path confidence coverage gap

## Scope delivered

- `AttackerSecurityStateTraceProjector` adds `incomplete_local_view` when `SecurityEvidencePathRecord.PathConfidenceBand` is not `Confirmed`.

## Still open

- None for path-confidence-only projection; snapshot search caps are [slice 5](FND153_SLICE5_SEARCH_COVERAGE_TRACE_GAP.md).

## Verification

- `AttackerSecurityStateTraceProjectorTests`