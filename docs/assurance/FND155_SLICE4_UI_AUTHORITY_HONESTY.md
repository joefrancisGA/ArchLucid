> **Scope:** Contributor — operator UI honors FND-155 `SuppressAuthoritativeExposureClaims` on ranked path reader surfaces.

# FND-155 slice 4 — UI authority honesty

## Scope delivered

- Map `stateAwarePathAuthority` from rank detail/summary, operational finding detail, and remediation prioritization ranked/score API payloads.
- When `suppressAuthoritativeExposureClaims` is true:
  - Rank reader sentence uses prioritization-only withhold copy (no “Exposed on the network” clauses).
  - Path inspect rank section hides overall/dimension exposure prose and shows a withhold notice.
  - Remediation factory **priority queue** and **score simulator** withhold factor clauses (for example internet reachability) and show the same authority notice.
- Attack-path report **vulnerable paths** table reuses `SecurityEvidencePathRankReasonCell` (export-enriched authority).
- Shared helpers: `security-evidence-path-authority-display.ts`, `security-evidence-path-rank-reader-surface.ts`, `remediation-priority-reader-surface.ts`.

## Still open

- Export bundles outside operator UI.

## Verification

- `security-evidence-path-authority-display.test.ts`
- `security-evidence-path-rank-reader-surface.test.ts`
- `remediation-priority-reader-surface.test.ts`
- `RemediationPriorityReasonCell.test.tsx`
- `SecurityEvidencePathInspectPanel.test.tsx`