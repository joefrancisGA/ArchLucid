> **Scope:** Contributor reference for the offline cohort manifest for FND-178 V2 finding-identity evaluation (follow-up to closed FND-062).

# FND-178 representative cohort manifest

**Engineering status (2026-12-07):** Manifest, synthetic report, summarizer, and CI are **closed** for delivered scope. Authorized cohort population and live V2 rollout are **G-ASSURANCE-19** only.

Use `scripts/assurance/regression-evidence/fnd178-finding-identity-cohort.json` to pin an authorized cohort before enabling live V2 matching.

## Manifest fields

| Field | Notes |
| --- | --- |
| `schemaVersion` | Must be `fnd178-cohort/v1` |
| `status` | `template` (engineering/synthetic) or `authorized` (owner-approved cohort) |
| `cohorts[].cohortId` | Stable id for summarizer join |
| `cohorts[].tenantId` / `workspaceId` / `projectId` / `runId` | Scope of the sealed comparison |
| `cohorts[].baselineIdentityAlgorithm` | Must remain `adr0063-sha256-normalized-category-message-v1` until a deliberate migration |
| `cohorts[].v2CandidatePath` | Sealed fixture or export location for V2 candidates |
| `cohorts[].reportSha256` | SHA-256 of the pinned report JSON (`json.dumps(..., sort_keys=True, separators=(",", ":"))`) |

## Offline summarizer

```bash
python3 scripts/assurance/summarize_fnd178_finding_identity_cohort.py \
  --manifest scripts/assurance/regression-evidence/fnd178-finding-identity-cohort.json \
  --report scripts/assurance/regression-evidence/fnd178-synthetic-cohort-report.json
```

Report fields: `v1EqualsV2`, `disagreements`, `collisions`, `v2Unavailable`. Treat `v2Unavailable` separately — do not score it as a correct split.

CI: `.github/workflows/fnd178-finding-identity-cohort.yml` runs `scripts/ci/tests/test_fnd178_cohort_manifest.py`.

## Rollout rule

Keep V1 live unless collision and disagreement rates are reviewed on an **authorized** cohort. The checked-in synthetic report is not customer evidence and does not authorize live V2 matching.
