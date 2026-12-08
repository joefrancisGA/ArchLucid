# FND-140 staging receipt checklist (owner)

Engineering ships **offline** four-receipt pins under `docs/assurance/evidence/fnd140/` (`LATEST`). Promotion is tracked as **G-ASSURANCE-46** in `GTM_BACKLOG.md`.

## Before staging

| Step | Reference |
| --- | --- |
| Offline regression green on integrating `master` | `bash scripts/assurance/fnd140_regression.sh`, `FND140_PREFLIGHT_GATES.md` |
| FND-136 SQL history named cases (no skips) | `.github/workflows/fnd136-conditional-approval-history.yml` |
| FND-140 writer→index handoff on disposable SQL | `FND140_SQL_PIPELINE_SLICE.md` |
| FND-137 selection unit slice | `.github/workflows/fnd137-revalidation-selection.yml` |
| Staging writer + index handoff (when receipts need live index) | **G-OPS-29** |
| Durable FND-138/139 lifecycle on staging path | **FND-138** / **FND-139** engineering rows |

## On staging (live product entry)

1. Pin **suite** `tests/assurance/fnd140/waiver-worlds.json` and **release SHA** (staging build commit).
2. For **ArchLucid** and **SecureNow**, produce **full** and **incremental** receipts through normal product evaluators.
3. Capture producer entry point, test-scope identity, job/log links, and canonical receipt bytes.
4. Run `scripts/assurance/evaluate_conditional_risk_acceptance.py compare` with the same suite pin and receipt digests.
5. Require `oracleCompareStatus: pass` on all seven worlds at every checkpoint.

## After compare passes

1. Store staging artifacts in owner-controlled evidence storage (do not commit secrets).
2. Owner records promotion decision; set `promotionAuthorized` only after sign-off.
3. Mark **G-ASSURANCE-46** Done in `GTM_BACKLOG.md`.
