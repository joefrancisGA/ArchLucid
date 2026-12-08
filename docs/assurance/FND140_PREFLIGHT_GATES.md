# FND-140 promotion preflight (engineering)

Offline product receipts are **not** promotion. Before owner promotion, confirm:

| Gate | Workflow / command |
| --- | --- |
| Harness + four receipts | `bash scripts/assurance/fnd140_regression.sh` |
| FND-136 SQL writer (named cases) | `.github/workflows/fnd136-conditional-approval-history.yml` |
| FND-140 writer→index SQL handoff | `.github/workflows/fnd140-sql-pipeline.yml` |
| FND-137 selection unit slice | `.github/workflows/fnd137-revalidation-selection.yml` |
| Committed pins | `docs/assurance/evidence/fnd140/LATEST` + `test_fnd140_committed_evidence` |

Staging four receipts from **live** product entry and `promotionAuthorized: true` remain **owner** steps; track **G-ASSURANCE-46** in `GTM_BACKLOG.md`. Procedure: `FND140_STAGING_RECEIPT_CHECKLIST.md`. Baseline: `FND140_ENGINEERING_CLOSEOUT.md`.