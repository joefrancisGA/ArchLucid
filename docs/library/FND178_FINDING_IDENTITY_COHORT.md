> **Scope:** Contributor reference for the offline cohort manifest for FND-178 V2 finding-identity evaluation (follow-up to closed FND-062).

# FND-178 representative cohort manifest

Use `scripts/assurance/regression-evidence/fnd178-finding-identity-cohort.json` to pin an authorized cohort before enabling live V2 matching.

Each entry records:

- `tenantId`, `workspaceId`, `projectId`, `runId` scope
- `baselineIdentityAlgorithm` (must remain `adr0063-sha256-normalized-category-message-v1` until a deliberate migration)
- `v2CandidatePath` pointing at sealed fixture or export location

Run comparison with existing read-only tooling (`docs/adr/FND-006-finding-identity-deduplication.md`) and attach TRX/JSON evidence. Keep V1 live unless collision and disagreement rates are reviewed.