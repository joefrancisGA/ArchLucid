# FND-169 engineering closeout — bounded differential mutation execution

**Status:** Engineering complete (2026-12-09). Maps to test-governance **TG-AUD-07**. Canonical mutation doc: [`MUTATION_TESTING_STRYKER.md`](../library/MUTATION_TESTING_STRYKER.md).

## Shipped

| Area | Evidence |
| --- | --- |
| Manual differential dispatch | `.github/workflows/stryker-pr.yml` — required `workflow_dispatch` inputs `base_sha` / `head_sha`; no `github.event.pull_request` |
| Revision validation | `scripts/ci/stryker_pr_plan.py` `--verify-dispatch-revisions`; exact checkout + merge-base checks in workflow |
| Path planner | Same **10** targets as scheduled CI (`FULL_MATRIX` in `stryker_pr_plan.py`) |
| Scheduled matrix parity | `.github/workflows/stryker-scheduled.yml` matrix == `FULL_MATRIX` |
| Baseline inventory parity | `scripts/ci/stryker-baselines.json` labels == `FULL_MATRIX` (asserted in CI tests) |
| Differential evidence gates | `scripts/ci/stryker_evidence.py`, `assert_stryker_score_vs_baseline.py` with `--base`, `--require-console-evidence`, `--allow-zero-denominator` on PR lane |
| Contract tests | `scripts/ci/tests/test_stryker_pr_dispatch.py`, `scripts/ci/tests/test_stryker_scheduled_matrix.py`, `scripts/ci/tests/test_assert_stryker.py` |
| Doc reconcile | `MUTATION_TESTING_STRYKER.md` — **ten** scheduled targets including **ApplicationGraphMergeProperties** |

## Not in scope (unchanged policy)

- Per-PR automatic Stryker (disabled 2026-08-30 for runner congestion).
- Comprehensive master CI or broad mutation on every push.
- Lowering committed baselines or `thresholds.break` without product decision.

## Commands

```bash
python3 scripts/ci/stryker_pr_plan.py --self-test
python3 -m unittest scripts.ci.tests.test_stryker_pr_dispatch scripts.ci.tests.test_stryker_scheduled_matrix
python3 scripts/tests/test_fnd169_engineering_closeout_smoke.py
```

Manual differential (operator):

```bash
# GitHub Actions → Stryker (PR differential) → Run workflow → base_sha + head_sha (40-char SHAs)
```