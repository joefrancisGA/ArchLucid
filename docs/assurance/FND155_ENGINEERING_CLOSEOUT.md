> **Scope:** Contributor — engineering closeout for FND-155 reporting authority slices 1–4 on branch `cursor/fnd155-rank-authority-gate-6436` ([PR #10546](https://github.com/joefrancisGA/ArchLucid/pull/10546)).

# FND-155 engineering closeout — path authority and materialization

**Status:** Engineering **delivered** for slices 1–4 (API + operator UI + attack-path JSON export).

## Shipped

| Slice | Delivered |
| --- | --- |
| **1** | `AttackerSecurityStatePathAuthorityGateEvaluator`; path detail + `GET …/attacker-state-path-authority` |
| **2** | Rank list/detail; attack-path report vulnerable rows enriched post-assembly |
| **3** | Finding detail; remediation prioritization ranked rows + score explanation |
| **4** | UI withhold copy on path rank, inspect, remediation priority queue; path detail authority fallback |

Shared resolver: `AttackerSecurityStatePathAuthorityResolver`. All surfaces pin **`AuthorizesExecution: false`**.

Slice docs: `FND155_SLICE1_PATH_AUTHORITY_GATE.md` through `FND155_SLICE4_UI_AUTHORITY_HONESTY.md`.

## Verification (representative)

- `AttackerSecurityStatePathAuthorityGateEvaluatorTests`
- `SecurityEvidencePathRankQueryServiceTests`
- `OperationalSecurityFindingDetailAuthorityTests`
- `RemediationPrioritizationRankBatchTests`
- `SecurityEvidencePathRankSummaryAuthorityEnricherTests`
- UI: `security-evidence-path-authority-display.test.ts`, `remediation-priority-reader-surface.test.ts`, `RemediationPriorityReasonCell.test.tsx`, `RemediationFactoryAttackPathReportSection.test.tsx`, `security-evidence-path-api.test.ts`

## Owner / follow-on

- Exports that bypass standard operational-security DTOs (board packs, unrelated blob triggers).
- Automated guard that rank summaries in new report assemblers must enrich or delegate to rank query (optional ratchet).