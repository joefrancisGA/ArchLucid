> **Scope:** Contributor — operator UI honors FND-155 `SuppressAuthoritativeExposureClaims` on ranked path reader surfaces.

# FND-155 slice 4 — UI authority honesty

## Scope delivered

- Map `stateAwarePathAuthority` from rank detail/summary and operational finding detail API payloads.
- When `suppressAuthoritativeExposureClaims` is true:
  - Rank reader sentence uses prioritization-only withhold copy (no “Exposed on the network” clauses).
  - Path inspect rank section hides overall/dimension exposure prose and shows a withhold notice.
- Shared helpers: `security-evidence-path-authority-display.ts`, `security-evidence-path-rank-reader-surface.ts`.

## Still open

- Remediation factory ranked tables if they construct ranks without API authority field (defaults to legacy reader sentence until API supplies authority).
- Export bundles outside operator UI.

## Verification

- `security-evidence-path-authority-display.test.ts`
- `security-evidence-path-rank-reader-surface.test.ts`
- `SecurityEvidencePathInspectPanel.test.tsx`