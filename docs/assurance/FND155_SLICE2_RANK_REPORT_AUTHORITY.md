> **Scope:** Contributor — engineering slice for FND-155 authority on ranked path list/detail and attack-path report rows; finding materialization remains open.

# FND-155 slice 2 — rank and report authority propagation

## Scope delivered

- `SecurityEvidencePathRankSummaryResponse.StateAwarePathAuthority` on ranked list rows when hops exist.
- `SecurityEvidencePathRankDetailResponse.StateAwarePathAuthority` on rank detail reads.
- Attack-path reports inherit the same summaries via `SecurityEvidencePathReportAssembler` (no separate copy path).

## Still open

- Finding materialization / export surfaces that do not flow through path rank or detail DTOs.
- UI copy that must respect `SuppressAuthoritativeExposureClaims` on ranked rows.

## Verification

- `SecurityEvidencePathRankQueryServiceTests` (list + detail authority)