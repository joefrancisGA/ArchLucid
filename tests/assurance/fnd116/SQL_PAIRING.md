# FND-116 JSON oracle ↔ SQL integration pairing

Cross-reference between the portable JSON oracle in `conflict-gate-cases.json` and executable SQL-backed gates. Keep these pairs aligned when adding cases or changing adjudication semantics.

| Oracle case `id` | JSON harness (`ArchLucid.Application.Tests`) | SQL harness (`ArchLucid.Api.Tests`) |
| --- | --- | --- |
| `sealed-historical-replay-conflict` | `Fnd116CrossProductConflictGateHarnessTests` — fixture kind `sealedHistoricalReplayConflict` (`hasCommitBlockingFailures`, `evaluateFreshness: historical`) | `Fnd116StorageConflictSqlIntegrationTests.Storage_capture_conflict_is_not_adjudicated_by_finding_merge_and_fresh_control_can_seal` (focused API SQL workflow) |
| `storage-resource-coverage-conflict` | `storageResourceCoverageConflict` fixture kind | Same SQL integration test (storage capture authority row semantics) |
| `storage-capture-conflict-sql-oracle-twin` | Duplicate portable expect pin for SQL pairing visibility (same fixture kind as storage row) | `Fnd116StorageConflictSqlIntegrationTests` (see `scripts/ci/focused-api-sql-cases.txt`) |
| `authority-absence-cannot-seal` | Same harness — kinds tied to `canAssertAbsence: false` | Covered indirectly by storage capture + commit conflict suites; extend SQL when adding new absence cases |
| `mounted-export-negative` | `Fnd116MountedExportConflictGateTests` (sealed historical + commit-blocking engine failure) | UI: `RunDetailArtifactsExportsSection.test.tsx`, `GoldenManifestExportMenu.behavior.test.tsx`, consulting DOCX blocked reason wiring |
| `commit-output-integrity-conflict-gate` | `commitBlockingEngineFailureConflict` fixture kind | `Fnd116CommitConflictGateTests` (`CommitOutputIntegrityService` / merge engine failure lane) |

**Agent verification (scoped):**

```bash
export PATH="$HOME/.dotnet:$PATH"
dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj \
  --filter 'FullyQualifiedName~Fnd116CrossProductConflictGateHarnessTests|FullyQualifiedName~Fnd116MountedExportConflictGateTests'
```

Focused API SQL case file: `scripts/ci/focused-api-sql-cases.txt` (row for `Fnd116StorageConflictSqlIntegrationTests`).

## When disposable staging is green (`pr-focused-api-sql`)

Run SQL pairing only after the focused workflow succeeds on the same commit. Oracle case ids that **must** stay aligned with SQL evidence on staging:

| Oracle `id` | SQL test / workflow row |
| --- | --- |
| `storage-resource-coverage-conflict` | `Fnd116StorageConflictSqlIntegrationTests.Storage_capture_conflict_is_not_adjudicated_by_finding_merge_and_fresh_control_can_seal` |
| `storage-capture-conflict-sql-oracle-twin` | Same SQL test (portable twin pin) |
| `sealed-historical-replay-conflict` | Same SQL test (historical replay authority semantics) |
| `commit-output-integrity-conflict-gate` | `Fnd116CommitConflictGateTests` — `Direct_commit_cannot_skip_the_conflict_hold_with_optional_quality_gate_disabled` (Application.Tests, in-memory; SQL twin not in `focused-api-sql-cases.txt` yet) |

**Commit-output note:** `Fnd116CommitConflictGateTests` runs in `ArchLucid.Application.Tests` (in-memory). A dedicated Api.Tests twin for `commit-output-integrity-conflict-gate` is still open.

| Oracle `id` | Adjunct SQL commit path (not 1:1 twin) |
| --- | --- |
| `commit-output-integrity-conflict-gate` | `PreSealFindingConflictSqlIntegrationTests.Approved_run_reuses_original_sql_queue_input_and_seals_only_without_other_blockers` (pre-seal / queue checkpoint semantics on disposable SQL — see `focused-api-sql-cases.txt`) |

Agent-only JSON harness does **not** substitute for SQL runs listed above. Attach workflow URL + SHA to release evidence when claiming FND-116 SQL pairing closure.