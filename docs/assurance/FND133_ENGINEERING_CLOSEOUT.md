# FND-133 — engineering closeout (partial, 2026-12-07)

**Status:** Engineering **partial closeout** for governed maintenance-window **shadow** review, authenticated cohort observation, policy-pin drift binding, SQL audit custody rehearsal, and maintenance-aware temporal recollection deferral at inventory reconcile. **Production notice dispatcher, live deferral, and staffed cohort enrollment** remain **GTM only**; the Critical backlog row stays open for those slices.

## Verified engineering scope

| Slice | Evidence |
| --- | --- |
| Shadow policy + preview | `GovernedMaintenanceShadowPolicy`, `GovernedMaintenanceNoticePreview`, `GovernedMaintenanceShadowReview` |
| Durable shadow audit | `GovernedMaintenanceShadowJournal` (`AlertMaintenanceShadowScheduled/Decision/Completed`) |
| Policy-pin drift (offline) | `GovernedMaintenanceShadowTicketBinding`, `tests/assurance/fnd133/cohort-enrollment-manifest.json` |
| Authenticated cohort pass | `GovernedMaintenanceShadowCohort`, `SignedMaintenanceShadowEvidenceReader`, 24 `SignedMaintenanceShadowEvidenceReaderTests` |
| SQL custody rehearsal | `Fnd133MaintenanceShadowSqlTests`, `.github/workflows/fnd133-maintenance-shadow.yml` |
| Maintenance × temporal bridge | `MaintenanceWindowInstantClassification`, `MaintenanceAwareTemporalRecollectionGate`, inventory reconcile deferral disposition |
| Regression | `GovernedMaintenanceShadowReviewTests`, `GovernedMaintenanceShadowPolicyTests`, `GovernedMaintenanceShadowCohortTests`, Core classification/gate tests |
| Python smokes | `scripts/tests/test_fnd133_cohort_manifest_smoke.py`, `scripts/tests/test_fnd133_closeout_doc_smoke.py` |

## Behavioral honesty

- Shadow review never calls the alert dispatcher or changes delivery state.
- Critical, high, mandatory, and unclassified notices always take the ordinary path.
- Default inventory materialize reconcile still passes `OutsideAllWindows` until policy windows are wired at the host.
- Overlapping maintenance windows do not defer temporal recollection (ambiguous placement).

## Explicitly not closed here (engineering + GTM)

| Follow-up | Tracking |
| --- | --- |
| Production deferral / coalescing dispatcher, scheduled recheck worker, staffed cohort enrollment | **[G-ASSURANCE-45](../go-to-market/GTM_BACKLOG.md)** |
| Wire operational safety maintenance windows into materialize-time placement (beyond deferral seam) | **FND-133** Critical row (remaining) |

## Commands (local regression)

```bash
python3 scripts/tests/test_fnd133_cohort_manifest_smoke.py
python3 scripts/tests/test_fnd133_closeout_doc_smoke.py
export PATH="$HOME/.dotnet:$PATH"
dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj -c Release \
  --filter 'FullyQualifiedName~GovernedMaintenanceShadowReviewTests|FullyQualifiedName~GovernedMaintenanceShadowPolicyTests|FullyQualifiedName~GovernedMaintenanceShadowCohortTests'
dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj -c Release \
  --filter 'FullyQualifiedName~InventorySnapshotTemporalReconciliationTests.Defers_recollection_during_single_authorized_maintenance_window'
dotnet test ArchLucid.Core.Tests/ArchLucid.Core.Tests.csproj -c Release \
  --filter 'FullyQualifiedName~MaintenanceWindowInstantClassificationTests|FullyQualifiedName~MaintenanceAwareTemporalRecollectionGateTests'
dotnet test ArchLucid.Api.Tests/ArchLucid.Api.Tests.csproj -c Release \
  --filter 'FullyQualifiedName~SignedMaintenanceShadowEvidenceReaderTests'
# SQL proof (requires ARCHLUCID_FND133_REHEARSAL_SQL):
# dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj -c Release \
#   --filter 'FullyQualifiedName~Fnd133MaintenanceShadowSqlTests'
```