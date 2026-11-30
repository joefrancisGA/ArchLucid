# Shared architecture quality scorecard (#5390)

Sixteen **engineering governance** dimensions with evidence pointers and weights. This scorecard does **not** invent or replace ArchLucid review **category scores** shown in the product UI.

## Usage

```bash
python3 scripts/ci/check_shared_architecture_quality_scorecard.py
```

Data: `config/engineering/shared_architecture_quality_scorecard.v1.json`

| Lane | Meaning |
|------|---------|
| `archlucid_lane` | Primary consumer for architecture-review product evidence |
| `securenow_lane` | Primary consumer for SecureNow security product evidence |

Both lanes may share a dimension; product-specific gates stay separately tracked in `BETA_EVIDENCE_MATRIX.json` (SecureNow beta) vs ArchLucid pilot/readiness docs.

## Promotion to PASS

Each dimension needs:

- `status`: `PASS` | `FAIL` | `UNKNOWN` | `BLOCKED`
- `result_reference`: immutable workflow / artifact URL
- `commit_sha`: full 40-character Git SHA tested

## CI failure triage

For security PRs, pipe failing job logs through:

```bash
gh pr checks <pr> --json name,state,bucket,link | ...
# or: gh run view <run-id> --log-failed | python3 scripts/ci/classify_ci_check_failures.py
```

Only merge when required checks are green. See `docs/engineering/CI_FAILURE_TRIAGE_5390.md` and `.github/BRANCH_PROTECTION.md`.
