# FND-133 — engineering closeout (2026-12-08)

**Status:** Engineering tracking **closed** for governed maintenance-window **shadow** review, authenticated cohort observation, policy-pin drift binding, SQL audit custody rehearsal, maintenance-aware temporal recollection deferral at inventory and retained-path reconcile, and project-default **MaintenanceCapturePlacement** on materialize and intended-reachability when operational safety settings are registered (API and Host composition). **Production notice dispatcher deferral/coalescing, live staffed cohort enrollment, and authorized production activation** remain **GTM only**.

## Verified engineering scope

| Slice | Evidence |
| --- | --- |
| Shadow policy + preview | `GovernedMaintenanceShadowPolicy`, `GovernedMaintenanceNoticePreview`, `GovernedMaintenanceShadowReview` |
| Durable shadow audit | `GovernedMaintenanceShadowJournal` (`AlertMaintenanceShadowScheduled/Decision/Completed`) |
| Policy-pin drift (offline) | `GovernedMaintenanceShadowTicketBinding`, `tests/assurance/fnd133/cohort-enrollment-manifest.json` |
| Authenticated cohort pass | `GovernedMaintenanceShadowCohort`, `SignedMaintenanceShadowEvidenceReader`, `SignedMaintenanceShadowEvidenceReaderTests` |
| SQL custody rehearsal | `Fnd133MaintenanceShadowSqlTests`, `.github/workflows/fnd133-maintenance-shadow.yml` |
| Maintenance × temporal bridge | `MaintenanceWindowInstantClassification`, `MaintenanceAwareTemporalRecollectionGate`, `MaintenanceCapturePlacementResolver`, inventory + path reconcile deferral, `MaintenanceCapturePlacement` on materialize results |
| Host wiring | `OperationalSafetyPolicySettings` registered in `InfraEvidenceCompositionModule` |
| Regression | `GovernedMaintenanceShadowReviewTests`, `GovernedMaintenanceShadowPolicyTests`, `GovernedMaintenanceShadowCohortTests`, placement/deferral tests, Core classification/gate tests |
| Python smokes | `scripts/tests/test_fnd133_cohort_manifest_smoke.py`, `scripts/tests/test_fnd133_closeout_doc_smoke.py` |

## Behavioral honesty

- Shadow review never calls the alert dispatcher or changes delivery state.
- Critical, high, mandatory, and unclassified notices always take the ordinary path.
- Temporal recollection defers only for **inside single window** placement; overlapping windows and expired captures do not defer.
- Production alert coalescing/deferral and staffed cohort execution require separate owner activation per GTM.

## Explicitly not closed here (GTM)

| Follow-up | Tracking |
| --- | --- |
| Live maintenance-window notice deferral/coalescing dispatcher, staffed shadow cohort, production temporal reassessment during active windows | **[G-ASSURANCE-45](../go-to-market/GTM_BACKLOG.md)** |

## Commands (local regression)

```bash
python3 scripts/tests/test_fnd133_cohort_manifest_smoke.py
python3 scripts/tests/test_fnd133_closeout_doc_smoke.py
export PATH="$HOME/.dotnet:$PATH"
dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj -c Release \
  --filter 'FullyQualifiedName~GovernedMaintenanceShadowReviewTests|FullyQualifiedName~GovernedMaintenanceShadowPolicyTests|FullyQualifiedName~GovernedMaintenanceShadowCohortTests|FullyQualifiedName~MaintenanceCapturePlacementResolverTests|FullyQualifiedName~InventorySnapshotTemporalReconciliationTests.Defers_recollection_during_single_authorized_maintenance_window|FullyQualifiedName~RetainedPathTemporalReconciliationTests.Defers_path_recollection_during_single_authorized_maintenance_window'
dotnet test ArchLucid.Core.Tests/ArchLucid.Core.Tests.csproj -c Release \
  --filter 'FullyQualifiedName~MaintenanceWindowInstantClassificationTests|FullyQualifiedName~MaintenanceAwareTemporalRecollectionGateTests'
dotnet test ArchLucid.Api.Tests/ArchLucid.Api.Tests.csproj -c Release \
  --filter 'FullyQualifiedName~SignedMaintenanceShadowEvidenceReaderTests'
# SQL proof (requires ARCHLUCID_FND133_REHEARSAL_SQL):
# dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj -c Release \
#   --filter 'FullyQualifiedName~Fnd133MaintenanceShadowSqlTests'
```