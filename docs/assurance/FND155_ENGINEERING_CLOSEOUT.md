> **Scope:** Contributor — engineering closeout for FND-155 reporting authority slices 1–5 on `master`.

# FND-155 engineering closeout — path authority and materialization

**Status:** Engineering **delivered** for slices 1–5 (API + operator UI + attack-path JSON export + snapshot search-coverage on authority paths).

## Shipped

| Slice | Delivered |
| --- | --- |
| **1** | `AttackerSecurityStatePathAuthorityGateEvaluator`; path detail + `GET …/attacker-state-path-authority` |
| **2** | Rank list/detail; attack-path report vulnerable rows enriched post-assembly |
| **3** | Finding detail; remediation prioritization ranked rows + score explanation |
| **4** | UI withhold copy on path rank, inspect, remediation priority queue; path detail authority fallback |
| **5** | Shared `AttackerSecurityStateTraceAssembly` + `AttackerSecurityStateTraceCoverageGapEnricher`; resolver, rank/report/inspector/remediation paths load snapshot search-coverage before authority mapping |

Shared resolver: `AttackerSecurityStatePathAuthorityResolver`. Trace assembly and coverage enricher from FND-153 slice 5 are shared by the trace query service, gate evaluator, and resolver entry points. All surfaces pin **`AuthorizesExecution: false`**.

Slice docs: `FND155_SLICE1_PATH_AUTHORITY_GATE.md` through `FND155_SLICE5_SEARCH_COVERAGE_AUTHORITY.md`.

Upstream trace gap (FND-153): [`FND153_SLICE5_SEARCH_COVERAGE_TRACE_GAP.md`](FND153_SLICE5_SEARCH_COVERAGE_TRACE_GAP.md).

## Verification (representative)

- `AttackerSecurityStatePathAuthorityGateEvaluatorTests`
- `AttackerSecurityStateTraceQueryServiceTests` (search-coverage → `incomplete_local_view` on authority assembly)
- `SecurityEvidencePathRankQueryServiceTests` (list + detail authority; search-coverage withholding)
- `SecurityEvidencePathInspectorQueryServiceTests` (detail authority; compile + existing authority expectations)
- `OperationalSecurityFindingDetailAuthorityTests`
- `RemediationPrioritizationRankBatchTests`
- `SecurityEvidencePathRankSummaryAuthorityEnricherTests`
- UI: `security-evidence-path-authority-display.test.ts`, `remediation-priority-reader-surface.test.ts`, `RemediationPriorityReasonCell.test.tsx`, `RemediationFactoryAttackPathReportSection.test.tsx`, `security-evidence-path-api.test.ts`

## Owner / follow-on

- Exports that bypass standard operational-security DTOs (board packs, unrelated blob triggers).
- Automated guard that rank summaries in new report assemblers must enrich or delegate to rank query (optional ratchet).