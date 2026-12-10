# FND-166 engineering closeout — critical defect regression intake and CI

**Status:** Engineering **closed** for the bounded TG-AUD-04 intake and replay slice (2026-12-10). Maps to **FND-166** / **TG-AUD-04**. Policy: [Critical defect intake and CI](AUTOMATIC_REGRESSION_POLICY.md#critical-defect-intake-and-ci).

## Shipped

| Area | Evidence |
| --- | --- |
| Ledger enforcement | `scripts/assurance/regression_ledger.py` — confirmed-defect dispositions, digest-bound `regressionArtifact` / `regressionArtifactSha256`, `--enforce` vs report-only |
| Structured intake | `scripts/assurance/regression-evidence/critical-defects.json` — severity, `confirmed`, receipt pins, registered `replay` keys |
| Committed receipts | `scripts/assurance/regression-evidence/receipts/*.json` — baseline/corrected outcomes bound to pinned revisions |
| Gate CLI | `scripts/assurance/regression_evidence_gate.py` — intake validation vs PR base, up to five registered replays, canonical receipt regeneration and byte comparison |
| Product replay adapter | `scripts/assurance/regression_product_replay.py` — isolated disposable .NET project; production enumerator pinned across baseline/corrected revisions ([inclusive hop-limit defect](https://github.com/joefrancisGA/ArchLucid/pull/8349), [worked oracle](INDEPENDENT_ORACLE_WORKED_CASES.md#inclusive-intended-reachability-hop-limit)) |
| Manual CI lane | `.github/workflows/pr-regression-evidence.yml` — `workflow_dispatch` only; scoped assurance unittest discovery plus gate with `--fetch-missing` |
| Contract tests | `scripts/ci/tests/test_regression_evidence_gate.py`, `scripts/ci/tests/test_regression_product_replay.py`, ledger cases in `scripts/ci/tests/test_assurance_operations.py` |
| Delivery PRs | [#8316](https://github.com/joefrancisGA/ArchLucid/pull/8316), [#8582](https://github.com/joefrancisGA/ArchLucid/pull/8582), [#8589](https://github.com/joefrancisGA/ArchLucid/pull/8589) |

## Verification

```bash
python3 scripts/assurance/regression_ledger.py scripts/assurance/regression-evidence/critical-defects.json --enforce --artifact-root scripts/assurance/regression-evidence
python3 -m unittest discover -s scripts/ci/tests -p 'test_regression_evidence_gate.py' -v
python3 -m unittest discover -s scripts/ci/tests -p 'test_regression_product_replay.py' -v
python3 -m unittest scripts.ci.tests.test_assurance_operations -v
```

Operator replay (optional, requires network for `--fetch-missing` when pins are absent locally):

```bash
python3 scripts/assurance/regression_evidence_gate.py \
  --base <40-char-base-sha> --expected-head <40-char-head-sha> \
  --fetch-missing --output /tmp/critical-regression-evidence
```

## Informational hosted sample (not re-run for this closeout)

The [2026-12-03 backlog record](../ACTIVE_TECHNICAL_BACKLOG.md) pins a prior hosted verification at [Actions run 46427528270](https://github.com/joefrancisGA/ArchLucid/actions/runs/46427528270/job/141878257776): two ledger-validator replays (`FND-166-NULL-RECEIPT`, `FND-166-MISSING-DEFECTS`) and one in-memory product regression (`FND-171-INCLUSIVE-REACHABILITY-LIMIT`). [Artifacts 15381567860](https://github.com/joefrancisGA/ArchLucid/actions/runs/46427528270/artifacts/15381567860) matched [master `2b66c9a`](https://github.com/joefrancisGA/ArchLucid/commit/2b66c9a549b9c016d41f2d230da1e4043009ff77) byte for byte at that time. This closeout documents that evidence; it does not claim a new hosted execution.

## Out of scope (owner / policy)

- Universal or historical defect ledger coverage; arbitrary Markdown or issue intake.
- Replacing the legacy `al-bug-verify-proven-revert.py` sample or its ratchets.
- Automatic regression evidence on every PR without an explicit owner decision on branch protection and runner policy.
- **FND-163** procedure doc (separate closeout), **FND-165** advisory diff reporting, **FND-171** oracle traceability engineering closeout (delivered separately 2026-12-10).
- Broad regression-ledger expansion beyond registered critical intake rows.

Registered intake enforces structured critical rows and bounded replay adapters; it does not certify who executed commands or independently replay every cited revision outside registered probes.