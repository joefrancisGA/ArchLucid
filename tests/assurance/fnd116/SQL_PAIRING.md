# FND-116 JSON oracle ↔ SQL integration pairing

Cross-reference between the portable JSON oracle in `conflict-gate-cases.json` and executable SQL-backed gates. Keep these pairs aligned when adding cases or changing adjudication semantics.

| Oracle case `id` | JSON harness (`ArchLucid.Application.Tests`) | SQL harness (`ArchLucid.Api.Tests`) |
| --- | --- | --- |
| `sealed-historical-replay-conflict` | `Fnd116CrossProductConflictGateHarnessTests` — fixture kind `sealedHistoricalReplayConflict` (`hasCommitBlockingFailures`, `evaluateFreshness: historical`) | `Fnd116StorageConflictSqlIntegrationTests.Storage_capture_conflict_is_not_adjudicated_by_finding_merge_and_fresh_control_can_seal` (focused API SQL workflow) |
| `storage-resource-coverage-conflict` | `storageResourceCoverageConflict` fixture kind | Same SQL integration test (storage capture authority row semantics) |
| `storage-capture-conflict-sql-oracle-twin` | Duplicate portable expect pin for SQL pairing visibility (same fixture kind as storage row) | `Fnd116StorageConflictSqlIntegrationTests` (see `scripts/ci/focused-api-sql-cases.txt`) |
| `authority-absence-cannot-seal` | Same harness — kinds tied to `canAssertAbsence: false` | Covered indirectly by storage capture + commit conflict suites; extend SQL when adding new absence cases |
| `mounted-export-negative` | `Fnd116MountedExportConflictGateTests` | UI negative control in `run-detail-deliverables-evidence-conflict-export-blocked-reason.test.ts` (mounted export honesty) |
| `commit-output-integrity-conflict-gate` | `commitBlockingEngineFailureConflict` fixture kind | `Fnd116CommitConflictGateTests` (`CommitOutputIntegrityService` / merge engine failure lane) |

**Agent verification (scoped):**

```bash
export PATH="$HOME/.dotnet:$PATH"
dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj \
  --filter 'FullyQualifiedName~Fnd116CrossProductConflictGateHarnessTests|FullyQualifiedName~Fnd116MountedExportConflictGateTests'
```

Focused API SQL case file: `scripts/ci/focused-api-sql-cases.txt` (row for `Fnd116StorageConflictSqlIntegrationTests`).