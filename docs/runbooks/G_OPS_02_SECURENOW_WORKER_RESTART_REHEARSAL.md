# G-OPS-02 — SecureNow worker restart rehearsal (FND-075 remainder)

The **FND-075** engineering row is closed on `master`. Durable checkpoints, leases, and recovery flags shipped with migrations **439–440** and default-off configuration. **G-OPS-02** is the owner/ops receipt for **process-level** restart and duplicate-delivery behavior, including the **FND-076** negative-reuse check on the same restarted Worker.

Repository CI proves pinned disposable-SQL behavior. It does **not** substitute for an owner-attested isolated pilot. Pair successful receipts with **[G-OPS-18](../go-to-market/GTM_BACKLOG.md)** when enabling recovery flags outside CI.

## What “done” means

On an **isolated** disposable SQL catalog and a **real** `ArchLucid.Worker` process (or the approved hosted workflow below):

1. Admit a synthetic SecureNow job with durable recovery enabled per pilot policy.
2. Hard-stop the Worker after at least one durable stage checkpoint commits (not merely in-memory progress).
3. Start a **new** Worker process and redeliver the same admission.
4. Verify:
   - Completed stage output is **reused**, not recomputed or duplicated in publication.
   - The **original admission deadline** is preserved (no fresh budget on redelivery).
   - Terminal success is reported only after the job actually completes.
   - Stale fence/lease writes from the killed process are **rejected**.
   - **FND-076:** negative reuse is checked against independent full captures on the restarted Worker (`Actual_worker_checks_negative_reuse_against_independent_full_captures`).

Retain: **git SHA**, workflow run URL (if hosted), `summary.json`, checkpoint timeline notes, and flag configuration timeline when **G-OPS-18** applies.

## Hosted receipt (recommended)

1. Open **Actions → G-OPS-02 — SecureNow worker restart rehearsal**.
2. **Run workflow** on the pinned `git_ref` (release SHA or `master`).
3. Leave both toggles enabled unless you are intentionally splitting SQL-only from Worker-only evidence.
4. Download artifacts `g-ops-02-sql-rehearsal-*` and `g-ops-02-full-worker-*`.
5. Paste into the **G-OPS-02** row in [GTM_BACKLOG.md](../go-to-market/GTM_BACKLOG.md): run URL, SHA, pass/fail per job, and artifact names.

PRs still exercise the same cases when paths change via [pr-securenow-restart-rehearsal.yml](../../.github/workflows/pr-securenow-restart-rehearsal.yml).

## Local receipt (SDK + Docker)

### SQL admission rehearsal (no Worker host)

Documents lease/fence and redelivery at the repository layer. See [worker-restart README](../../scripts/assurance/regression-evidence/worker-restart/README.md).

```sh
dotnet build scripts/assurance/regression-evidence/worker-restart/SecureNowRestartRehearsal.csproj -c Release
bash scripts/ci/run_bounded_restart_sql_rehearsal.sh
```

### Actual Worker host

```sh
dotnet build ArchLucid.Api.Tests/ArchLucid.Api.Tests.csproj -c Release
dotnet build ArchLucid.Worker/ArchLucid.Worker.csproj -c Release -o /tmp/full-worker-rehearsal-build
export ARCHLUCID_FULL_WORKER_REHEARSAL_DLL=/tmp/full-worker-rehearsal-build/ArchLucid.Worker.dll
bash scripts/ci/run_disposable_api_sql_smoke.sh /tmp/g-ops-02-local \
  --case ArchLucid.Api.Tests.SecureNowFullWorkerRestartSqlIntegrationTests.Actual_worker_restarts_from_a_durable_secure_now_checkpoint \
  --case ArchLucid.Api.Tests.SecureNowFullWorkerRestartSqlIntegrationTests.Actual_worker_checks_negative_reuse_against_independent_full_captures
```

The wrapper fails if any selected case is skipped or not passed. Inspect `/tmp/g-ops-02-local/summary.json` and per-case `console.log`.

## Authority recovery (related, not G-OPS-02 scope)

Authority pre-seal restart parity uses disposable SQL cases such as `Same_pins_reuse_sql_checkpoints_and_publish_like_clean_after_interruption`. Run manually via [beta-evidence-restart-parity.yml](../../.github/workflows/beta-evidence-restart-parity.yml). **G-OPS-02** remains SecureNow Worker restart per GTM wording.

## References

- [FND-075 durable analysis recovery](../library/FND075_DURABLE_ANALYSIS_RECOVERY.md)
- [FND-075 engineering closeout](../assurance/FND075_076_084_086_ENGINEERING_CLOSEOUT.md)
- [RELEASE_BLOCKERS.md](RELEASE_BLOCKERS.md) — SecureNow Worker restart row