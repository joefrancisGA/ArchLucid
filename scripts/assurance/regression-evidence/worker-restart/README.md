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
