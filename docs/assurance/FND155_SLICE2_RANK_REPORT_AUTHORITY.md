> **Scope:** Contributor — engineering slice for FND-155 authority on ranked path list/detail and attack-path report rows; finding materialization is slice 3 (`FND155_SLICE3_FINDING_MATERIALIZATION_AUTHORITY.md`).

# FND-155 slice 2 — rank and report authority propagation

## Scope delivered

- `SecurityEvidencePathRankSummaryResponse.StateAwarePathAuthority` on ranked list rows when hops exist.
- `SecurityEvidencePathRankDetailResponse.StateAwarePathAuthority` on rank detail reads.
- Attack-path reports (inline JSON and `download=true` export) enrich vulnerable rank summaries with `StateAwarePathAuthority` via `SecurityEvidencePathRankSummaryAuthorityEnricher` after assembly.

## Still open

- UI copy that must respect `SuppressAuthoritativeExposureClaims` on ranked rows.
- Other export bundles that bypass `SecurityEvidencePathReportQueryService`.

## Verification

- `SecurityEvidencePathRankQueryServiceTests` (list + detail authority)
- `SecurityEvidencePathRankSummaryAuthorityEnricherTests`