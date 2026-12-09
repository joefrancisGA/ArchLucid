> Contributor guide. Neither tool approves intended behavior, asserts mounted coverage from fixture results, or changes an existing CI gate.

# Scoped review evidence

## FND-168: one golden cohort baseline

Use `python3 scripts/ci/review_golden_cohort_baseline_change.py --repo-root . declaration.json` for material expectation changes to `tests/golden-cohort/cohort.json`. Provide the full `base` and `head` commit IDs, a `rationale`, and an `intent` object with the tracked documentation `path` and precise `locator` at base. The `changes` array must identify every changed case and field with exact `before` and `after` values. Expected category arrays are compared in ordinal order.

The review packet names the affected checks and stays in `review-required` status. A human reviewer still determines whether the cited contract supports the change and whether affected consumers passed. Case membership and non-expectation changes are out of scope. This companion does not run golden drift, re-lock a cohort, or change a baseline.

## FND-170: operational dependency review example

The [FND-148 comparison](https://github.com/joefrancisGA/ArchLucid/pull/9284) was run on the exact changed files and the existing evaluator/model retrieved at commit `c1ba909ad27c967250e73f023c410fab61370001`. The local optimized warnings-as-errors harness used cached supporting assemblies. The retained VSTest report contains two passes and zero failures or skips. The TRX-reconciled component receipt is maintained by `record_fnd170_fnd148_verification_receipt.sh` and pinned in [review receipt](../../scripts/assurance/regression-evidence/fnd170-fnd148-review-receipt.json) (`status: verified` for both FND-148 consumers; mounted product consumer not pinned). See [FND-157/168/170/172 engineering closeout](FND157_168_170_172_ENGINEERING_CLOSEOUT.md).

| Affected boundary | Named check | Observed |
| --- | --- | --- |
| Dependency projection through the operational evaluator | `Two_alternatives_survive_a_replica_loss_but_not_their_common_dependency` | Passed in the local component harness |
| Exact snapshot binding and incomplete-coverage interpretation | `Incomplete_topology_preserves_uncertainty_and_foreign_snapshot_is_not_compared` | Passed in the local component harness |
| Mounted product consumer | Same shared-dependency case at mounted scope | Not run; no consumer was mounted |

The receipt is correctly **incomplete** for the mounted requirement. The tool reconciles exact VSTest cases and their supplied provenance metadata rather than inferring coverage depth from a TRX. It does not independently authenticate the runner. To repeat the review, supply a plan listing the target revision, each consumer/check, and its required level, plus an artifact manifest listing the relative TRX path, SHA-256, exact revision, command, attempt and level. Mounted claims must also name the integrated revision. Reconciliation with the two component checks alone does not satisfy the third row.

For claims that require runner binding, set `require_runner_binding: true` in the plan and add the runner's `run_id` to each artifact row. Pass the independently retained `--runner-record path.json --runner-record-sha256 <digest>`. Each runner row ties that `run_id` and `attempt` to `checkout_sha` (recorded from the actual checkout) and `artifact_sha256` (the exact TRX bytes, not an enclosing archive). A different head or attempt, a missing binding, or a digest mismatch cannot verify the check. In a focused runner, record these fields immediately after the test with `python3 scripts/assurance/record_runner_verification_binding.py scope.trx` before switching revisions. The recorder rejects tracked source changes but does not attest to the runner or untracked build inputs. Obtain the runner record digest from trusted custody separately from the test manifest. This offline reconciliation does not authenticate self-issued metadata or change a workflow.

## FND-172: strengthen a coupled expectation without removing its useful property

The no-op topology merge test retains its before/after invariance check. An independent worked example now requires the compute-only gap on both sides. The network-present control rejects that gap and requires the separate containment gap. The test source and the existing oracle inventory entry record both intent and provenance.

With a scratch-only fault that dropped the compute-only finding, the old comparison still passed because both outputs were empty. The strengthened test failed specifically because the expected gap was missing. With the analyzer unchanged, the decisioning subset passed. The fault-injection source is not part of this change.
