# FND-168 engineering closeout — golden-cohort baseline review packet

**Status:** Engineering **closed** for the bounded golden-cohort baseline review slice (2026-12-10). Complements the 2026-12-09 [FND-157/168/170/172 test-governance closeout](FND157_168_170_172_ENGINEERING_CLOSEOUT.md) and operator guidance in [scoped review evidence](FND168_FND170_SCOPED_REVIEW_EVIDENCE.md).

## Purpose

When locked expectations in `tests/golden-cohort/cohort.json` change materially, reviewers need a fail-closed packet that ties the diff to pinned Git revisions, an explicit rationale, and a versioned intended-behavior source—without auto-approving the change or rewriting the baseline.

`scripts/ci/review_golden_cohort_baseline_change.py` produces that packet. It reuses `assert_golden_cohort_baseline_locked.py` lock rules, reads **base** and **head** cohort snapshots from Git objects (not the worktree), reconciles declared `changes` rows against actual expectation diffs, and names the .NET drift/oracle checks affected by each field change.

## Review packet outputs

Successful reconciliation emits JSON with:

| Field | Meaning |
| --- | --- |
| `status` | Always `review-required` — human review still decides whether the cited contract supports the change |
| `base`, `head` | Full commit SHAs from the change declaration |
| `cohort` | Pinned path (`tests/golden-cohort/cohort.json`) |
| `rationale` | Operator-supplied justification |
| `intent` | Tracked documentation `path` under `docs/` and precise `locator` verified at `base` |
| `changes[]` | Per-case, per-field `before`/`after` with `affected_checks` (e.g. `GoldenCohortSimulatorDriftTests`, category oracle tests) |

Rejected inputs raise a non-zero exit with a concise error (missing rationale, locator not found at base, smuggled case membership, undeclared expectation changes, placeholder SHAs while locked, and similar).

CLI: `python3 scripts/ci/review_golden_cohort_baseline_change.py --repo-root . declaration.json`

## Tests and CI

| Evidence | Location |
| --- | --- |
| Unit tests | `scripts/ci/test_review_golden_cohort_baseline_change.py` — reconciliation, negative controls, CLI pinned-commit behavior |
| Governance workflow | `.github/workflows/fnd157-168-170-172-governance.yml` — `workflow_dispatch` only; runs the golden-cohort review unittest among sibling FND closeout checks |
| Group closeout smoke | `scripts/tests/test_fnd157_168_170_172_governance_closeout_smoke.py` |

## Verification

```bash
python3 -m unittest discover -s scripts/ci -p test_review_golden_cohort_baseline_change.py -v
```

## Out of scope (long-form intent)

- Live golden-cohort enrollment, expanding case membership, or promoting cohort definitions through staging or production without a separate scope review.
- Running simulator-vs-real drift, re-locking baselines (`golden-cohort lock-baseline`), or changing merge-blocking `assert_golden_cohort_baseline_locked.py` policy.
- Auto-approval of intended behavior; the packet names checks and stays `review-required`.
- Modifying production baseline SHAs or category expectations outside the declared review workflow.

Operators still follow `tests/golden-cohort/README.md` for nightly drift and lock discipline; use this script only when proposing explicit expectation updates with a complete declaration.