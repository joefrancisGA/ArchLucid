# FND-140 staging receipt checklist (owner)

Engineering ships **offline** four-receipt pins under `docs/assurance/evidence/fnd140/` (`LATEST`). Promotion requires **live** product entry receipts on an owner-authorized staging scope. This checklist does not substitute for promotion approval.

## Before staging

| Step | Reference |
| --- | --- |
| Offline regression green on integrating `master` | `bash scripts/assurance/fnd140_regression.sh`, `FND140_PREFLIGHT_GATES.md` |
| FND-136 SQL history named cases (no skips) | `.github/workflows/fnd136-conditional-approval-history.yml` |
| FND-140 writer→index handoff on disposable SQL | `FND140_SQL_PIPELINE_SLICE.md` |
| FND-137 selection slice | `.github/workflows/fnd137-revalidation-selection.yml` |
| Durable FND-138/139 lifecycle wired on staging path | FND-138/FND-139 backlog rows |

## On staging (live product entry)

1. Pin **suite** `tests/assurance/fnd140/waiver-worlds.json` and **release SHA** (staging build commit).
2. For **ArchLucid** and **SecureNow**, produce **full** and **incremental** receipts through normal product evaluators (not `fnd140-conditional-receipt` CLI).
3. Capture producer entry point, test-scope identity, job/log links, and canonical receipt bytes for each of the four modes.
4. Run `scripts/assurance/evaluate_conditional_risk_acceptance.py compare` with the same suite pin and receipt digests.
5. Require `oracleCompareStatus: pass` on all seven worlds at every checkpoint (same bar as offline CI).

## After compare passes

1. Store staging artifacts outside this repo or in owner-controlled evidence storage (do not commit secrets or customer identifiers).
2. Owner records promotion decision; only then may harness manifests set `promotionAuthorized: true` (engineering commits keep `false`).
3. Reconcile **FND-137** / **FND-140** backlog rows per owner sign-off on evidence scope.

## Not in scope for agents

- Staging connection strings, writer principals, or tenant-scoped waiver mutation
- Auto-merge or backlog row removal without owner authorization