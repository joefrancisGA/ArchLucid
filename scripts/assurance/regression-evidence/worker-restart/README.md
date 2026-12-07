# SecureNow crash and checkpoint rehearsal

This is a two-process rehearsal against the production SQL admission and
checkpoint repositories with a synthetic stage result. A supervisor hard-stops
the first child after durable progress and starts a different process. The
replacement waits for lease expiry, preserves the original input and
deadline on redelivery, reuses the exact saved stage and rejects the killed
owner's stale write. It must not mark an incomplete job succeeded. The test
does not start the full `ArchLucid.Worker` host or execute live analysis engines.

Start a disposable SQL Server on loopback only. Create a new database named
`ArchLucidRestartRehearsal` followed by a unique lowercase 32-character GUID in
N format. Apply the repository migrations
`439_AnalysisStageRecovery.sql`, `440_AnalysisStageRecoveryHistory.sql`, and
`441_AnalysisStageCoverageReason.sql` in that database. Set
`ARCHLUCID_RESTART_REHEARSAL_SQL` to the disposable connection string, using
`127.0.0.1` and an explicit port. Do not capture the connection string in logs.
Run the project in Release and discard the database and SQL instance after the
rehearsal.

```sh
dotnet run -c Release --project scripts/assurance/regression-evidence/worker-restart/SecureNowRestartRehearsal.csproj
```

## Actual Worker host

The focused workflow also runs a separate, opt-in SQL integration case that
launches the real `ArchLucid.Worker.dll` twice. The existing API test host
materializes a synthetic extractor capture without doing analysis. The fixture
admits it with the legacy recovery pin from the built Worker and places a
temporary SQL application-lock pause on the next stage claim for that one job.
The test confirms the prior-snapshot checkpoint committed before it kills
the first Worker. It releases the pause only after the original process exits.
The replacement must complete the same admission without refreshing the
deadline or rewriting the committed checkpoint. The original fence must not
accept a stale terminal write.

The focused CI summary records the replacement's observed milestones as
`worker_recovery_progress`: host lease acquired, original job reclaimed,
and saved checkpoint reused. The list contains only those markers, not
Worker output. Missing markers mean the milestone was not observed, not that
the Worker necessarily failed to reach it. The test verdict is unchanged.

To run on a machine with the SDK and Docker, build `ArchLucid.Api.Tests`
and `ArchLucid.Worker` in Release, point `ARCHLUCID_FULL_WORKER_REHEARSAL_DLL`
at the Worker DLL, and run the existing disposable SQL wrapper with the case
below. The wrapper fails if the selected case is skipped or did not pass.

```sh
bash scripts/ci/run_disposable_api_sql_smoke.sh /tmp/new-full-worker-result \
  --case ArchLucid.Api.Tests.SecureNowFullWorkerRestartSqlIntegrationTests.Actual_worker_restarts_from_a_durable_secure_now_checkpoint
```

This is local hosted process recovery in the synthetic single-catalog
topology. It does not connect to Azure, validate staging rollback, or claim
coverage of versioned-graph replay.

Owner operational receipt for **FND-075** / **G-OPS-02**: [G_OPS_02_SECURENOW_WORKER_RESTART_REHEARSAL.md](../../../../docs/runbooks/G_OPS_02_SECURENOW_WORKER_RESTART_REHEARSAL.md).

## Pinned hosted receipt (update after green run)

| Field | Value |
| --- | --- |
| `git_ref` | _pending_ |
| Workflow | `pr-securenow-restart-rehearsal` or `g-ops-02-securenow-worker-restart` |
| Run URL | _pending_ |
| SQL rehearsal job | _pending_ |
| Actual Worker job | _pending_ |
