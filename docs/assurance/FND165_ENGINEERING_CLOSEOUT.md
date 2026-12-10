# FND-165 engineering closeout — advisory test-integrity diff reporting

**Status:** Engineering **closed** for the bounded TG-AUD-03 advisory reporting slice (2026-12-10). Complements the 2026-11-27 owner advisory closure in [TEST_INTEGRITY_AND_ORACLE_EVIDENCE.md](TEST_INTEGRITY_AND_ORACLE_EVIDENCE.md) (pilot [#8333](https://github.com/joefrancisGA/ArchLucid/pull/8333), [#8339](https://github.com/joefrancisGA/ArchLucid/pull/8339), [#8343](https://github.com/joefrancisGA/ArchLucid/pull/8343)).

## Shipped

| Area | Evidence |
| --- | --- |
| Diff scanner | `scripts/ci/report_test_integrity_diff.py` — report-only signals, no merge judgment |
| Review dispositions | `scripts/ci/test-integrity-review.json` schema + review helpers |
| Contract tests | `scripts/ci/tests/test_report_test_integrity_diff.py`, `scripts/ci/tests/test_test_integrity_review.py` |
| Manual report lane | `.github/workflows/pr-test-integrity-report.yml` — `workflow_dispatch` with `base_sha` / `head_sha` |
| Reconciliation CI | `.github/workflows/fnd165-test-integrity-reconciliation.yml` |
| Calibration record | [TEST_INTEGRITY_AND_ORACLE_EVIDENCE.md](TEST_INTEGRITY_AND_ORACLE_EVIDENCE.md) — measured misses, advisory decision |
| Policy linkage | [AI_ASSISTED_DEVELOPMENT_GOVERNANCE.md](../engineering/AI_ASSISTED_DEVELOPMENT_GOVERNANCE.md) §23 procedure — [FND-163 closeout](FND163_ENGINEERING_CLOSEOUT.md); scanner is adjunct, not auto-enforcement |
| Smoke | `scripts/tests/test_fnd165_engineering_closeout_smoke.py` |

## Verification

```bash
python3 -m unittest scripts.ci.tests.test_report_test_integrity_diff -v
python3 -m unittest scripts.ci.tests.test_test_integrity_review -v
python3 scripts/tests/test_fnd165_engineering_closeout_smoke.py -v
```

Manual diff report (operator):

```bash
# GitHub Actions → Test integrity and oracle provenance report → base_sha + head_sha (40-char SHAs on the selected branch)
```

## Out of scope (owner / GTM)

- Risk-stratified human labeling cohort and agreed false-positive / miss thresholds for merge blocking.
- Branch-protection or required-check promotion without explicit owner approval (**G-ASSURANCE-48**).
- Per-PR automatic workflow at scale (runner policy; manual dispatch only by design).
- Exhaustive repository-wide recall of every test-weakening pattern (documented scanner limits remain).

Signals are **review leads** under the FND-163 procedure; they do not approve or block merges.