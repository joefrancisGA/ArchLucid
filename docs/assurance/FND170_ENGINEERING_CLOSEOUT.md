# FND-170 engineering closeout — FND-148 component verification receipt

**Status:** Engineering **closed** for the TRX-reconciled **component** verification receipt slice (2026-12-10). Grouped test-governance context: [FND-157/168/170/172 engineering closeout](FND157_168_170_172_ENGINEERING_CLOSEOUT.md). Scoped review narrative: [FND-168/FND-170 scoped review evidence](FND168_FND170_SCOPED_REVIEW_EVIDENCE.md).

## Shipped surfaces

| Area | Evidence |
| --- | --- |
| Record script | `scripts/assurance/record_fnd170_fnd148_verification_receipt.sh` — runs the two `OperationalDependencyConcentrationTests` cases, pins TRX + plan + artifacts, writes reconciled receipt |
| Pinned receipt | `scripts/assurance/regression-evidence/fnd170-fnd148-review-receipt.json` |
| Review plan + artifacts | `fnd170-fnd148-review-plan.json`, `fnd170-fnd148-evidence/artifacts.json`, `fnd170-fnd148-evidence/fnd170-fnd148-component.trx` |
| Reconciliation engine | `scripts/assurance/reconcile_verification_receipt.py` |
| Reconcile unittest | `scripts/assurance/test_fnd170_fnd148_verification_receipt_reconcile.py` |

### Named component consumers (FND-148 operational dependency)

| Consumer | Check |
| --- | --- |
| Dependency projection and operational evaluator | `OperationalDependencyConcentrationTests.Two_alternatives_survive_a_replica_loss_but_not_their_common_dependency` |
| Snapshot binding and incomplete-coverage projection | `OperationalDependencyConcentrationTests.Incomplete_topology_preserves_uncertainty_and_foreign_snapshot_is_not_compared` |

## What `verified` means

Receipt `status: verified` is **declared-tests-and-artifacts-only** reconciliation, not a human sign-off or mounted-product attestation:

1. The review plan lists each consumer, exact fully qualified test identity, and required evidence level (`component`).
2. The artifact manifest names the retained TRX path, SHA-256 digest, git revision, command, attempt, and level.
3. `reconcile_verification_receipt.py` loads the TRX bytes, confirms digest and structure, matches each planned check to a **Passed** outcome in that file, and requires plan revision to align with artifact metadata.

The tool does **not** infer coverage depth beyond the named cases, authenticate the runner, or satisfy a **mounted** product consumer row. Reconciliation with the two component checks alone leaves the mounted requirement **unpinned** (see scoped review evidence).

## Verification

```bash
export PATH="$HOME/.dotnet:$PATH"
bash scripts/assurance/record_fnd170_fnd148_verification_receipt.sh
(cd scripts/assurance && python3 -m unittest test_fnd170_fnd148_verification_receipt_reconcile.py -v)
```

Re-run the record script when `OperationalDependencyConcentrationTests` filters or receipt metadata change; commit receipt/TRX updates only when HEAD legitimately moves or evidence was regenerated on current `master`.

## Out of scope (owner follow-on)

- FND-148 **mounted** product consumer for operational dependency concentration (HTTP-mounted path; no consumer pinned in this receipt).
- Changes to FND-148 evaluators or expanding the plan beyond the two component checks without authorized scope.
- FND-157, FND-168, FND-172, and adaptive-scheduling long-form intent (see group closeout).

**Owner follow-on:** When a mounted consumer exists, extend the review plan with `required_level: mounted`, record integrated revision and runner binding per [scoped review evidence](FND168_FND170_SCOPED_REVIEW_EVIDENCE.md), and pin a separate receipt slice — do not treat component `verified` as mounted coverage.