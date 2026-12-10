# FND-171 engineering closeout — registered oracle traceability

**Status:** Engineering **closed** for the bounded requirements-to-test traceability slice (2026-12-10). Complements the 2026-11-27 independent-oracle pilot closure in [TEST_INTEGRITY_AND_ORACLE_EVIDENCE.md](TEST_INTEGRITY_AND_ORACLE_EVIDENCE.md).

## Shipped

| Area | Evidence |
| --- | --- |
| Registry manifest | `scripts/assurance/regression-evidence/independent-oracles.json` — schema v1, pinned provenance per registered test |
| Manifest validator | `scripts/assurance/check_independent_oracles.py` — HEAD pin and source locator checks |
| Ledger linkage | `TEST-ASPECTS-0116` rows in `docs/engineering/test-aspects-review-ledger.jsonl` for every registered oracle **path** |
| Reconciliation CLI | `scripts/ci/reconcile_oracle_traceability.py` — `ensure-ledger`, `verify` |
| PR advisory lane | Existing `.github/workflows/pr-test-integrity-report.yml` oracle step |
| Scoped test lane | Existing `.github/workflows/pr-independent-oracle-project-tests.yml` |
| CI workflow | `.github/workflows/fnd171-oracle-traceability-reconciliation.yml` |
| Contract tests | `scripts/ci/tests/test_oracle_traceability_reconciliation.py`, `scripts/tests/test_fnd171_engineering_closeout_smoke.py` |

## Verification

```bash
HEAD="$(git rev-parse HEAD)"
python3 scripts/assurance/check_independent_oracles.py --head "$HEAD"
python3 scripts/ci/reconcile_oracle_traceability.py verify --head "$HEAD"
python3 -m unittest scripts.ci.tests.test_oracle_traceability_reconciliation -v
python3 scripts/tests/test_fnd171_engineering_closeout_smoke.py -v
python3 -m unittest scripts.ci.tests.test_test_integrity_review -v
```

## Out of scope (long-form intent)

- Exhaustive systematic Test Aspects review of every test file in the repository (~full nonblank LOC denominator).
- Repo-wide automatic proof that every critical test has independent oracle provenance outside the registered manifest scope.
- Making the FND-165 diff guard or oracle checks required merge gates without separate owner authorization.
- Hosted certification of full Application test projects when compilation resource limits prevent execution (see oracle evidence doc).

Operators extend the registered scope by updating `independent-oracles.json`, re-running `ensure-ledger` at the integration SHA, and keeping worked-case documentation aligned.