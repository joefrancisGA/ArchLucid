# FND-167 engineering closeout — test discovery and execution reconciliation

**Status:** Engineering **closed** for the bounded TG-AUD-05 slice (2026-12-09). Maps to **FND-167** / **TG-AUD-05**.

## Shipped

| Area | Evidence |
| --- | --- |
| Vitest UI unit inventory | `scripts/ci/ui_unit_vitest_inventory.py` + existing `ui_unit_vitest_shards.json` partition guard |
| Fast-core corset shard inventory | `scripts/ci/fast_core_corset_inventory.py` + `fast_core_corset_shards.json` duplicate/missing project checks |
| TRX execution summary | `scripts/ci/vstest_trx_summary.py` — discovered/executed/passed/failed/skipped/time-out counts |
| Quarantine registry | `scripts/ci/test_scope_quarantines.v1.json` — owner, reason, expiry, replacement verification |
| Reconciliation CLI | `scripts/ci/reconcile_test_scope.py` — `verify-inventories`, `reconcile-trx`, `reconcile-trx-policy` |
| Scope catalog | `scripts/ci/test_runner_scopes.v1.json` — registered inventories + FND-011 four-group TRX policy |
| CI workflow | `ci.yml` job **CI: FND-167 test scope reconciliation (path lane)**; manual **`workflow_dispatch`** on `.github/workflows/fnd167-test-governance-reconciliation.yml` |
| Contract tests | `scripts/ci/tests/test_test_runner_reconciliation.py` — zero-test, scoped pass, quarantine expiry/replacement negative controls |

## Verification

```bash
python3 scripts/ci/reconcile_test_scope.py verify-inventories
python3 -m unittest scripts.ci.tests.test_test_runner_reconciliation -v
python3 -m pytest scripts/ci/tests/test_ui_unit_vitest_shards.py -q
python3 scripts/tests/test_fnd167_engineering_closeout_smoke.py
```

## Out of scope (long-form intent)

- Repo-wide automatic ingestion of every CI runner TRX into a central database.
- Blanket minimum test-count gates on full master CI.
- Exhaustive whole-repository Test Aspects LOC breadth beyond the registered-oracle manifest (registered-oracle traceability **FND-171** closed 2026-12-10).
- Diff-aware PR **blocking** for test weakening — owner remainder **G-ASSURANCE-48** (advisory diff reporting **FND-165** closed 2026-12-10).

Operator extension: add scopes to `test_runner_scopes.v1.json` and time-bounded rows to `test_scope_quarantines.v1.json`; call `reconcile-trx` from focused workflows the same way FND-124 rejects zero-test TRX inline.