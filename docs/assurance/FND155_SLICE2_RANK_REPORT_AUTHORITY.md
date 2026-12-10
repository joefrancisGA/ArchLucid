> **Scope:** Contributor — engineering slice for FND-155 authority on ranked path list/detail and attack-path report rows; finding materialization is slice 3 (`FND155_SLICE3_FINDING_MATERIALIZATION_AUTHORITY.md`).

# FND-155 slice 2 — rank and report authority propagation

## Scope delivered

- `SecurityEvidencePathRankSummaryResponse.StateAwarePathAuthority` on ranked list rows when hops exist.
- `SecurityEvidencePathRankDetailResponse.StateAwarePathAuthority` on rank detail reads.
- Attack-path reports inherit the same summaries via `SecurityEvidencePathReportAssembler` (no separate copy path).

## Still open

- UI copy that must respect `SuppressAuthoritativeExposureClaims` on ranked rows.
- Export bundles outside rank/detail/finding DTOs.

## Verification

- `SecurityEvidencePathRankQueryServiceTests` (list + detail authority)