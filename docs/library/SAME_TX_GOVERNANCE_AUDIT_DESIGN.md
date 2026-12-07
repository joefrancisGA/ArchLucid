> **Scope:** Contributor-reference — TB-956 co-commit governance disposition rows with Required audit events (INV-003 mitigation).

**Audience:** Contributors and internal assurance reviewers.

# Same-transaction governance audit writes

**Last updated:** 2026-09-08

## Problem

**TB-953** fail-closed (`LogOrThrowAsync`) stops silent audit loss but still allowed **domain committed, audit failed → HTTP 500** when `TryTransitionFromReviewableAsync` opened its own Serializable transaction and committed before the Required audit insert ran.

## Decision

Use **same SQL transaction** for the hottest governance paths first:

1. `GovernanceApprovalRequests` status transition (approve / reject)
2. Required durable audit row (`GovernanceApprovalApproved` / `GovernanceApprovalRejected`)

Infrastructure already exists:

- `IAuditService.LogAsync(AuditEvent, IArchLucidUnitOfWork, CancellationToken)`
- `DapperAuditRepository.AppendAsync(..., IDbConnection, IDbTransaction)`
- `IGovernanceApprovalRequestRepository.TryTransitionFromReviewableAsync(..., connection, transaction)` (**TB-956**)

Transactional **audit outbox** is deferred — not needed while `AppendAsync` supports enlistment.

## In scope

| Path | Domain write | Required audit | Co-commit |
|------|--------------|----------------|-----------|
| Approve | `TryTransitionFromReviewableAsync` → Approved | `GovernanceApprovalApproved` | Yes (SQL UoW) — **TB-956** |
| Reject | `TryTransitionFromReviewableAsync` → Rejected | `GovernanceApprovalRejected` | Yes (SQL UoW) — **TB-956** |
| Submit | `GovernanceApprovalRequests` create | `GovernanceApprovalSubmitted` | Yes (SQL UoW) — **ADR 0083 / LP-09** |
| Promote | `GovernancePromotionRecords` create (+ optional approval → Promoted) | `GovernanceManifestPromoted` | Yes (SQL UoW) — **ADR 0083 / LP-09** |
| Activate | `GovernanceEnvironmentActivations` create | `GovernanceEnvironmentActivated` | Yes (SQL UoW) — **ADR 0083 / LP-09** |
| Finding thumbs feedback | `dbo.FindingFeedback` insert | `FindingFeedbackRecorded` | Yes (SQL UoW) — **FindingFeedbackService** |
| Operator inferred connection confirm/dismiss | `dbo.OperatorInferredConnections` status UPDATE | `OperatorInferredConnectionConfirmed` / `OperatorInferredConnectionDismissed` | Yes (SQL UoW) — **OperatorInferredConnectionService** |
| Operator disposition (TB-112) | `dbo.Runs` disposition columns | `RunOperatorGovernanceDispositionRecorded` | Yes (SQL UoW) — **TB-956** wave 2 |
| Authority manifest finalize (SQL) | `sp_FinalizeManifest` / finalize procedure + supersede | `Run.CommitCompleted` (+ lifecycle transition) | Yes (SQL UoW) — **TB-956** wave; `ManifestFinalizationService` |
| Risk waiver create | `dbo.RiskExceptions` insert | `RiskExceptionCreated` | Yes (SQL UoW) — **TB-956** wave 2 |
| Risk waiver revoke | `dbo.RiskExceptions` status → Revoked | `RiskExceptionRevoked` | Yes (SQL UoW) — **TB-956** wave 2 |
| Risk waiver renew | `dbo.RiskExceptions` expiry/rationale update | `RiskExceptionRenewed` | Yes (SQL UoW) — **TB-956** wave 2 |
| Operational step approve | `CommitApprovalInScopeAsync` (managed operational binding) | `RemediationOperationalPlanReviewDecision` (`approval-commit-requested`) | Yes (SQL UoW) — **trust-spine / TB-956 wave** |
| Operational step bind (prepare) | `UpdateInScopeAsync` (managed operational binding attachment) | `RemediationOperationalPlanReviewDecision` (`binding-requested`) | Yes (SQL UoW) — **trust-spine / TB-956 wave** |
| Architecture review archive | `ArchiveUnsealedRunAsync` (scoped unsealed run) | `ArchitectureReviewArchived` | Yes (SQL UoW) — **trust-spine / TB-956 wave**; `ArchitectureRunArchiveService` |
| Architecture DOCX (sync package + async jobs) | `RunExportRecords` insert via `RunExportAuditService.RecordAsync` (`DocxExportController.ExportRunDocx`, `BackgroundJobWorkUnitExecutor`) | `ArchitectureDocxExportGenerated` | Yes (SQL UoW) — **TB-956** (t33 async, t36 sync package); export types `RunExportAuditNames.ArchitecturePackageDocx` / `RunExportAuditNames.AnalysisReportDocxAsync` / `RunExportAuditNames.AnalysisReportConsultingDocxAsync`, format `RunExportAuditNames.FormatDocx`, resolution `RunExportAuditNames.ResolutionArchitecturePackageSync` or `RunExportAuditNames.ResolutionAsyncBackgroundJob` |
| Declared connection create | `dbo.SecurityDeclaredConnections` insert | `SecurityDeclaredConnectionCreated` | Yes (SQL UoW) — **trust-spine / TB-956**; `SecurityDeclaredConnectionService` |
| Declared connection renew | `dbo.SecurityDeclaredConnections` renewal columns | `SecurityDeclaredConnectionRenewed` | Yes (SQL UoW) — **trust-spine / TB-956**; `SecurityDeclaredConnectionService` |
| Declared connection revoke | `dbo.SecurityDeclaredConnections` status → Revoked | `SecurityDeclaredConnectionRevoked` | Yes (SQL UoW) — **trust-spine / TB-956**; `SecurityDeclaredConnectionService` |
| Declared connection expiry processed | `dbo.SecurityDeclaredConnections` `ExpiryProcessedUtc` | `SecurityDeclaredConnectionExpired` | Yes (SQL UoW) per row after status flip — **trust-spine / TB-956**; `SecurityDeclaredConnectionService.SweepExpiredAsync` |
| Asset assertion create | `dbo.SecurityAssetAssertions` insert | `SecurityAssetAssertionCreated` | Yes (SQL UoW) — **trust-spine / TB-956**; `SecurityAssetAssertionService` |
| Asset assertion renew | `dbo.SecurityAssetAssertions` renewal columns | `SecurityAssetAssertionRenewed` | Yes (SQL UoW) — **trust-spine / TB-956**; `SecurityAssetAssertionService` |
| Asset assertion revoke | `dbo.SecurityAssetAssertions` status → Revoked | `SecurityAssetAssertionRevoked` | Yes (SQL UoW) — **trust-spine / TB-956**; `SecurityAssetAssertionService` |
| Asset assertion expiry processed | `dbo.SecurityAssetAssertions` `ExpiryProcessedUtc` | `SecurityAssetAssertionExpired` | Yes (SQL UoW) per row after status flip — **trust-spine / TB-956**; `SecurityAssetAssertionService.SweepExpiredAsync` |
| Operational security finding ingest | `dbo.OperationalSecurityFindings` insert/update (+ metadata/observation) | `OperationalSecurityFindingIngested`, `OperationalSecurityFindingDeduplicated` | Yes (SQL UoW) — **trust-spine / TB-956**; `OperationalSecurityFindingIngestService` |
| Operational security exception create | `dbo.OperationalSecurityExceptions` insert (+ linked finding `Exception` status when `FindingId` set) | `OperationalSecurityExceptionCreated` | Yes (SQL UoW) — **trust-spine / TB-956**; `OperationalSecurityExceptionService` |
| Operational security exception revoke | `dbo.OperationalSecurityExceptions` status → Revoked (+ finding reopen when last active waiver ends) | `OperationalSecurityExceptionRevoked` | Yes (SQL UoW) — **trust-spine / TB-956**; `OperationalSecurityExceptionService` |
| Operational security exception expiry processed | `dbo.OperationalSecurityExceptions` `ExpiryProcessedUtc` (+ finding reopen observation when applicable) | `OperationalSecurityExceptionExpired` | Yes (SQL UoW) per row after status flip — **trust-spine / TB-956**; `OperationalSecurityExceptionService.SweepExpiredAsync` |
| SecureNow question disposition (answer / ignore / reopen) | Enlisted `TryUpsertAsync` (disposition MERGE) | `SecureNowQuestionDisposition.Answered` / `.Ignored` / `.Reopened` | Yes (SQL UoW) — **trust-spine / TB-956**; `SecureNowQuestionDispositionService`; InMemory post-commit sequential residual |

Denial-only operational review audits and non-managed legacy approval remain sequential (no durable state pairing or informational-only). Expired review window after `binding-requested` keeps sequential deny audit without instance update.

## Out of scope (unchanged)

- Risk waiver `MarkExpired` housekeeping + `RiskExceptionExpired` rows (still sequential pre-flight / companion)
- Informational audit (**TB-001**) — remains best-effort `TryLogAsync`
- Baseline `Architecture.RunCompleted` log channel — still informational; durable `Run.CommitCompleted` echo co-commits on SQL finalize

## ADR 0083 reference

Contract: [`0083-promote-activate-submit-same-tx-audit.md`](../architecture/adrs/0083-promote-activate-submit-same-tx-audit.md). **Do not** weaken approve/reject co-commit from **TB-956**.

## In-memory / test path

When `IArchLucidUnitOfWork.SupportsExternalTransaction` is false, approve/reject, submit/promote/activate, and risk-waiver create/revoke/renew retain sequential transition-then-audit behavior (unit tests with in-memory repos). The same rule applies to **`ManifestFinalizationService.FinalizeLegacyAsync`**: in-memory/tests commit the run header and outbox enqueue first, then fail-closed `ManifestFinalized` via standalone `LogAsync`. **`SecureNowQuestionDispositionService`** follows the same split: production SQL co-commits answer/ignore/reopen Required audits with enlisted `TryUpsertAsync`; InMemory commits the disposition row first, then writes Required audit via standalone `LogAsync` (post-commit residual).

## Manifest finalize (legacy sequential)

Production SQL uses `sp_FinalizeManifest` (`FinalizeSqlAsync`). The **legacy sequential** path co-commits when a SQL UoW is available (enlisted `UpdateAsync`, `LogAsync(event, uow)`, enlisted outbox enqueue, then `CommitAsync`). See `ManifestFinalizationServiceSameTxAuditTests`.

## Verification

- Unit: `GovernanceWorkflowServiceSameTxAuditTests`, `FindingFeedbackServiceSameTxAuditTests` — mocks SQL UoW; asserts `LogAsync(event, uow)` before `CommitAsync`; rollback on audit failure
- Unit: `ManifestFinalizationServiceSameTxAuditTests` — legacy sequential path; SQL enlisted ordering; in-memory commit-then-audit ordering
- Unit: `RiskExceptionServiceSameTxAuditTests` — create/revoke/renew co-commit + rollback on audit failure
- Unit: `RemediationInstanceServiceOperationalReviewTests` — operational approve (`approval-commit-requested`) and prepare (`binding-requested`) co-commit + rollback on audit failure when SQL UoW is available
- Unit: `ArchitectureRunArchiveServiceSameTxAuditTests` — unsealed run archive co-commit + rollback on audit failure
- Unit: `SecurityDeclaredConnectionServiceSameTxAuditTests` — create/revoke co-commit ordering + rollback on audit failure when SQL UoW is available
- Unit: `SecurityAssetAssertionServiceSameTxAuditTests` — create/renew/revoke/expiry SameTx co-commit ordering + rollback on audit failure when SQL UoW is available
- Unit: `OperationalSecurityFindingIngestServiceSameTxAuditTests` — ingest/dedupe co-commit ordering + rollback on audit failure when SQL UoW is available
- Unit: `SecureNowQuestionDispositionServiceSameTxAuditTests` — answer/ignore/reopen upsert co-commit; rollback on optimistic MERGE conflict (`TryUpsertAsync` false) without audit/commit; rollback on audit failure; InMemory post-commit ordering
- Unit: `OperationalSecurityExceptionServiceSameTxAuditTests` — create/revoke/expiry-processed co-commit ordering + rollback on audit failure when SQL UoW is available
- Unit: `DocxExportControllerAuditTests` — sync architecture-package DOCX `RecordAsync` taxonomy + optional `compareWithRunId` metadata on `PersistedAnalysisExportRequest`
- Contract: existing parallel transition tests unchanged
- Orphan probe **TB-955**: should not fire for new approve/reject/submit/promote/activate/waiver rows after co-commit ships

## Residual dual-write

Draft Keep-mine (`DraftIntakeForceOverwriteApplied`) co-commits on SQL UoW when `SupportsExternalTransaction` is true.

SCIM `RoleOverriddenByScim` co-commits with the user patch or replace when the unit of work can enlist. Seat reservation stays outside that transaction and is compensated only when the user row does not commit.

`IdentityCustomRoleAssigned` co-commits with the assignment insert when the unit of work can enlist. Finding disposition trail audits remain informational mirrors after the concurrency repository commits until promoted to Required.

Architecture DOCX export paths are in the in-scope table (`RecordAsync` when emit is enabled). Consulting analysis metadata and sync/async DOCX completion share that co-commit path on SQL UoW (`analysis-report-consulting-docx`, `architecture-package-docx`, `analysis-report-docx-async`, `analysis-report-consulting-docx-async`).

`ArchitectureRestrictToSharesEnabled` / `Disabled` co-commit on both the live PATCH path (`ArchitectureShareService.PatchRestrictToSharesAsync`) and the alternate `ArchitectureRestrictToSharesService.SetAsync` entry when the unit of work can enlist.

`SecureNowQuestionDisposition.Answered` / `.Ignored` / `.Reopened` co-commit with the disposition MERGE when the unit of work can enlist (`SecureNowQuestionDispositionService` + enlisted `TryUpsertAsync`). When enlistment is unavailable, Required audits remain post-commit sequential residual (same as other TB-956 InMemory paths above).

Risk waiver `MarkExpired` remains sequential housekeeping. Monitoring and fail-closed behavior from **TB-953**/**TB-955** still apply to any remaining sequential paths (for example InMemory post-commit Required audit).

Required historical replay completion/assurance/verified-for-use events (`HistoricalRecordedReplayCompleted`, `HistoricalIndependentAssuranceCompleted`, `HistoricalReplayArtifactVerifiedForUse`) remain **sequential audit-only** until a narrow SQL-enlistable durable marker exists beside the audit row (for example campaign `HistoricalRevalidationResults`, corrected-output retention, or production erasure completion). Trust-spine overnight tranche 42 stopped without outbox/DTF redesign; see FND-096 §Remaining production engineering.

Required **audit-source-of-truth** writes (no paired `dbo` domain mutate) are also out of overnight dual-write scope: `SecureNowPilotPathDispositionRecorded` (`SecureNowPilotPathDispositionService`), `SecureNowInvestigationEffortInputsRecorded` (`SecureNowInvestigationEffortInputService`), `PreSealFindingConflictAccepted` (`PreSealFindingConflictReviewService`), and `GovernanceMutationCorrectionRecorded` (`GovernanceMutationCorrectionService`). Fail-closed `LogOrThrowAsync` already applies; same-TX co-commit needs an enlistable non-audit durable marker first. Trust-spine overnight tranche 43 stopped without inventing that marker.
