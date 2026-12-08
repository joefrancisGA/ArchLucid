> **Scope:** Contributor-reference — Audit coverage matrix - full detail, tables, and links in the sections below.

> **Spine doc:** [`START_HERE.md`](../START_HERE.md).


# Audit coverage matrix

For **what counts as an audit event**, row-level fields, immutability guarantees, and how audit differs from application logs, read **[`AUDIT_EVENT_MODEL.md`](AUDIT_EVENT_MODEL.md)** first.

This document maps **state-changing** workflows to the audit signals they emit. ArchLucid has **three** durable or structured **channels** that share one **string catalog** in `ArchLucid.Core.Audit.AuditEventTypes`:

1. **Durable SQL audit** — `IAuditService.LogAsync` → `IAuditRepository.AppendAsync` → `dbo.AuditEvents` (`ArchLucid.Core.Audit.AuditEvent`). Event types use **top-level** `AuditEventTypes.*` constants (e.g. `RunStarted`, `GovernanceApprovalSubmitted`).
2. **Baseline mutation log** — `IBaselineMutationAuditService.RecordAsync` → structured **ILogger** lines only (`ArchLucid.Application.Common.BaselineMutationAuditService`). Event types use **`AuditEventTypes.Baseline.Architecture.*`** and **`AuditEventTypes.Baseline.Governance.*`** (namespaced string values). These **do not** populate `dbo.AuditEvents`.
3. **Platform SQL audit** — `IPlatformAuditRepository.AppendAsync` → `dbo.PlatformAuditEvents` (`ArchLucid.Core.Audit.PlatformAuditEvent`). Used for cross-tenant operator events (for example `TenantDataDeleted`); not filtered by tenant session scope.

`ArchLucid.Application.Governance.GovernanceAuditEventTypes` mirrors **`AuditEventTypes.Baseline.Governance`** values for documentation and some workflow code paths. **`GovernanceWorkflowService`** dual-writes: baseline channel with **`Baseline.Governance.*`** **and** `IAuditService` with top-level `GovernanceApprovalSubmitted` / `GovernanceApprovalApproved` / `GovernanceApprovalRejected` / `GovernanceManifestPromoted` / `GovernanceEnvironmentActivated` (durable `EventType` strings differ from baseline — see XML remarks on `AuditEventTypes.Baseline`).

---

## Quick reference: which channel logs what

**Audience:** security reviewers scanning durability and channel choice in under a minute. Field definitions and immutability depth: **[`AUDIT_EVENT_MODEL.md`](AUDIT_EVENT_MODEL.md)**.

### Channels (one row per channel)

| Channel | Storage target | Mutability guarantee | Example event types | Why this channel (durable vs log-only) |
|---------|----------------|----------------------|---------------------|----------------------------------------|
| **Durable SQL audit** | `dbo.AuditEvents` via `IAuditService.LogAsync` | **Append-only** for app role `ArchLucidApp` (`DENY UPDATE` / `DENY DELETE`; migration **`051_AuditEvents_DenyUpdateDelete.sql`**) | `RunStarted`, `GovernanceApprovalSubmitted`, `PolicyPackAssignmentCreated`, `GovernancePreCommitWarned` | **Authoritative tenant-scoped audit trail** — queryable via `GET /v1/audit`, export, and correlation search; this is what buyers mean by “audit log.” |
| **Baseline mutation log** | Structured **`ILogger`** lines only (`IBaselineMutationAuditService.RecordAsync`) | **Not** SQL append-only — follows **log pipeline retention/rotation** (SIEM or host logs) | `Baseline.Architecture.RunStarted`, `Baseline.Architecture.RunCompleted`, `Baseline.Governance.ApprovalSubmitted` | **Orchestration hot-path telemetry** — grep-friendly structured lines at mutation time; **not** the compliance ledger because rows are **not** written to `dbo.AuditEvents` unless explicitly bridged (see coordinator **`Run.*`** durable echo below). |
| **Platform SQL audit** | `dbo.PlatformAuditEvents` via `IPlatformAuditRepository.AppendAsync` | **Append-only** for app role `ArchLucidApp` (`DENY UPDATE` / `DENY DELETE`; migration **`168_PlatformAuditEvents.sql`**) | `TenantDataDeleted`, `TenantErasureOffboarded`, `TenantErasureApproved`, `SampleRunsPurged` | **Cross-tenant operator ledger** — actions that sit **outside** tenant session scope (offboarding, erasure, platform purge); **not** returned by tenant-scoped `/v1/audit` filters. |

**Coordinator bridge:** architecture run create / execute / commit / fail records **`Baseline.Architecture.*`** to the log-only channel first, then **`BaselineMutationAuditService`** echoes **`AuditEventTypes.Run.*`** into **`dbo.AuditEvents`** (retried on the critical path). Governance workflow **dual-writes** baseline **`Baseline.Governance.*`** **and** durable top-level governance types.

### Workflow areas → channel (where to look)

| Workflow area | Channel that records it | Durability guarantee | Representative event types |
|---------------|-------------------------|----------------------|----------------------------|
| **Governance** (approval submit/approve/reject, manifest promote, environment activate, dry-run) | **Durable SQL** (+ baseline log dual-write for workflow service) | Append-only SQL | `GovernanceApprovalSubmitted`, `GovernanceManifestPromoted`, `GovernanceDryRunRequested` |
| **Policy packs** (create, assign, archive, catalog promote) | **Durable SQL** | Append-only SQL | `PolicyPackAssigned`, `PolicyPackAssignmentCreated`, `PolicyPackCatalogPromoted` |
| **Pre-commit gate** (warn / block on commit) | **Durable SQL** (direct `IAuditService`; no baseline row) | Append-only SQL | `GovernancePreCommitWarned` |
| **Baseline mutation** (coordinator run lifecycle) | **Baseline log** **and** **durable echo** (`Run.*`) | Log: pipeline retention; SQL echo: append-only | Log: `Baseline.Architecture.RunStarted`; SQL: `Run.ExecuteStarted`, `Run.CommitCompleted` |
| **Cross-tenant operator action** (tenant delete, erasure, legal hold, sample purge) | **Platform SQL** | Append-only SQL | `TenantDataDeleted`, `TenantErasureOffboarded`, `TenantErasureLegalHoldSet` |
| **Authority / advisory pipeline** (run start/complete, manifest, exports) | **Durable SQL** | Append-only SQL | `RunStarted`, `RunCompleted`, `ManifestGenerated`, `ArtifactDownloaded` |

Full operation-level rows: **Operations → durable audit** and **Baseline mutation logging only** below. Known intentional absences (dry-run, LLM assist, read-path probes): **Known gaps**.

---

<!-- audit-core-const-count:480 -->

The HTML comment above is a **CI anchor**: `.github/workflows/ci.yml` runs `scripts/ci/assert_audit_const_count.py`, which parses every `public const string` across the `ArchLucid.Core/Audit/AuditEventTypes*.cs` family partials (top-level, `Run`, `Operation`, and `Baseline.*`), cross-checks names against the three appendix tables in this file, and compares the count to this comment. Update the comment whenever constants change, and extend the appendix rows below.

The same workflow runs `scripts/ci/assert_openapi_mutations_in_audit_matrix.py` against `ArchLucid.Api.Tests/Contracts/openapi-v1.contract.snapshot.json`: every **POST** / **PUT** / **DELETE** path must appear here as an explicit route (`POST /v1/…`, `PUT …/suffix`, etc.) or be listed only in `scripts/ci/openapi_audit_matrix_allowlist.txt` when grandfathered — **new** routes should update this matrix, not the allowlist.

---

## Design notes (ADR-style)

| Decision | Rationale |
|----------|-----------|
| **Circuit breaker → audit is fire-and-forget** | `CircuitBreakerGate` sits on the hot path; awaiting SQL or disk I/O would add tail latency and failure modes. The bridge schedules `LogAsync` on the thread pool and swallows exceptions so telemetry and breaker semantics stay reliable. |
| **Callback on `CircuitBreakerGate` instead of `IAuditService` in Core** | `ArchLucid.Core` must not reference persistence or host services. An optional `Action<CircuitBreakerAuditEntry>?` keeps tier boundaries; composition roots wire `CircuitBreakerAuditBridge.CreateCallback()`. |
| **`GetFilteredAsync` instead of overloading `GetByScopeAsync`** | Eight or more call sites and test doubles already depend on the original signature. A new method adds filtering without breaking consumers. |
| **Static matrix + CI guard** | Cheaper than runtime introspection of all call sites. The matrix can drift; `assert_audit_const_count.py` fails merge with a per-name diff when rows or the count marker disagree with `AuditEventTypes.cs`. |
| **Single Core catalog for baseline + durable** | Application references `ArchLucid.Core.Audit.AuditEventTypes.Baseline` so operators and developers have one file for all event-type strings; nested `Baseline` preserves namespaced baseline values without colliding with authority `RunStarted` / `RunCompleted`. |
| **Coordinator orchestration durable echo** | The coordinator orchestrators (`Create`, `Execute`, `Commit`) call `IBaselineMutationAuditService.RecordAsync` for baseline `Architecture.*` events; `BaselineMutationAuditService` appends one durable `dbo.AuditEvents` row per signal using **`AuditEventTypes.Run.*`** via `BaselineMutationAuditArchitectureDurableWriter` (legacy `CoordinatorRun*` constants were removed). Pre-commit governance warnings/blocks on commit still call `IAuditService.LogAsync` directly from `ArchitectureRunCommitOrchestrator`. Failures on the durable echo path are swallowed — audit must not break orchestration. |
| **Critical-path durable audit retry** | `Run.Created`, `Run.ExecuteStarted`, `Run.ExecuteSucceeded`, and `Run.CommitCompleted` echoes use `ArchLucid.Core.Audit.DurableAuditLogRetry` (short exponential backoff, default 3 attempts). `Run.Failed` uses a single attempt with inner `try/catch` in the writer. After exhaustion, failures are logged only — orchestration still completes. |
| **Non-coordinator provisioning audit** | SCIM, token admin, and other non-run flows call `IAuditService.LogAsync` without `DurableAuditLogRetry` — a failed append does not strand pipeline state; exhaustion on retried coordinator paths surfaces via **`archlucid_audit_write_failures_total`**. |
| **Database-level append-only on `dbo.AuditEvents`** | Migration **`051_AuditEvents_DenyUpdateDelete.sql`** (and the same idempotent **`DENY`** block in **`ArchLucid.Persistence/Scripts/ArchLucid.sql`** after the table DDL) issues **`DENY UPDATE`** and **`DENY DELETE`** on **`dbo.AuditEvents`** to the database role **`ArchLucidApp`** when that role exists. This closes the gap where code only `INSERT`s but ad-hoc SQL or bugs could mutate rows. **`dbo` / `db_owner`** are unaffected for break-glass. Local dev often has no **`ArchLucidApp`** role (app runs as **`dbo`** / SQL auth admin) — the migration **skips** until operators create the role and add the managed identity or SQL user (see **`docs/security/MANAGED_IDENTITY_SQL_BLOB.md`**). Deployments that only use **`db_datawriter`** without **`ArchLucidApp`** should create the role and move the app principal into it, or apply an environment-specific **`DENY`** to **`[db_datawriter]`** for this table. |

### Indexes on `dbo.AuditEvents`

| Index | Columns (notes) | Purpose |
|-------|-----------------|---------|
| **`IX_AuditEvents_Scope_OccurredUtc`** | `(TenantId, WorkspaceId, ProjectId, OccurredUtc DESC)` | Default newest-first listing within scope. |
| **`IX_AuditEvents_CorrelationId`** | `(CorrelationId)` **filtered** `WHERE CorrelationId IS NOT NULL` | Fast `GET /v1/audit/search?correlationId=…` and cross-request forensics. Added in migration **`055_AuditEvents_CorrelationId_RunId_Indexes.sql`**. |
| **`IX_AuditEvents_RunId_OccurredUtc`** | `(RunId, OccurredUtc DESC)` **filtered** `WHERE RunId IS NOT NULL` | Per-run audit timeline by `RunId`. Same migration. |
| **`IX_AuditEvents_OccurredUtc_EventId`** | `(OccurredUtc DESC, EventId DESC)` **INCLUDE** tenant/workspace/project + `EventType` + `ActorUserId` + `RunId` | Stable keyset pagination for `GET /v1/audit/search` when many events share the same `OccurredUtc`. Migration **`109_AuditEvents_OccurredUtc_EventId_KeysetIndex.sql`**. |

---

## Audit retrieval and export (read paths; no new `IAuditService` row)

Retention tiering (hot / warm / cold) and operational guidance: **`docs/AUDIT_RETENTION_POLICY.md`**.

| Capability | HTTP | Notes |
|------------|------|--------|
| Paginated audit (UI / API, newest first) | `GET /v1/audit` | Cap **500** rows per request. **Hot** tier (see retention doc). |
| Filtered audit search | `GET /v1/audit/search` | Cap **500**; keyset and filters. **Hot** tier. |
| Bulk export (compliance / archival) | `GET /v1/audit/export` | **`Accept: application/json`** or **`Accept: text/csv`**; UTC range **`fromUtc` / `toUtc`** (half-open); max **90 days** per request; **`maxRows`** clamped **1–10 000**; CSV sets **`Content-Disposition: attachment`**. **Warm** tier extraction to blob is **operator-scheduled** (see **`docs/AUDIT_RETENTION_POLICY.md`**). |
| CSV export (usability / offline analysis) | `GET /v1/audit/export/csv` | Always responds `text/csv` with `Content-Disposition: attachment`; same optional filter params as `GET /v1/audit/search` (`eventType`, `fromUtc`, `toUtc`, `correlationId`, `actorUserId`, `runId`) plus `maxRows` clamped **1-10 000** (default 10 000); no mandatory date range; requires `RequireAuditor` role. |

---

## Operations → durable audit (`IAuditService` → `dbo.AuditEvents`)

| Operation | Controller / service | Event type constant | Scope fields (RunId / ManifestId / ArtifactId) | DataJson (representative) |
|-----------|----------------------|---------------------|--------------------------------------------------|---------------------------|
| Authority pipeline manifest persisted | `AuthorityPipelineStagesExecutor` | `AuditEventTypes.ManifestGenerated` | RunId, ManifestId | `{ manifestHash, ruleSetId }` |
| Authority pipeline artifacts synthesized | `AuthorityPipelineStagesExecutor` | `AuditEventTypes.ArtifactsGenerated` | RunId, ManifestId | `{ bundleId, artifactCount }` |
| Authority run started (sync path, queued deferral, or queue resume) | `AuthorityRunOrchestrator` | `AuditEventTypes.RunStarted` | RunId | `{ projectId, queued, resumedFromQueue? }` |
| Authority run completed | `AuthorityRunOrchestrator` | `AuditEventTypes.RunCompleted` | RunId, ManifestId | `{ goldenManifestId, artifactBundleId, decisionTraceId }` |
| Authority replay executed | `AuthorityReplayController` | `AuditEventTypes.ReplayExecuted` | RunId | `{ mode, rebuilt manifest id? }` |
| Architecture run pin / unpin | `RunsController` (`PATCH /v1/architecture/run/{runId}/pin`) | `AuditEventTypes.RunPinStateChanged` | RunId | `{ isPinned }` |
| Operator saved view create | `OperatorSavedViewsController` (`POST /v1/operator/saved-views`) | `AuditEventTypes.OperatorSavedViewCreated` | Tenant/Workspace/Project from ambient scope | `{ viewId, surface, name, isShared }` — filter JSON not duplicated (may contain operator query terms) |
| Operator saved view delete | `OperatorSavedViewsController` (`DELETE /v1/operator/saved-views/{viewId}`) | `AuditEventTypes.OperatorSavedViewDeleted` | Tenant/Workspace/Project from ambient scope | `{ viewId }` |
| Run effective governance scope resolved at execute time | `ExecuteTimeGovernanceScopeCaptureService` (`ArchitectureRunExecuteOrchestrator` execute path) | `AuditEventTypes.RunGovernanceScopeResolved` | RunId | `{ runId, packAssignmentCount, coverageAssignmentCount, notAssessedDimensionCount, conflictCount, focusedPilotModeEnabled, cloudProvider }` |
| Run operator governance disposition (approve / defer / reject) | `AuthorityQueryController` (`POST /v1/authority/runs/{runId}/disposition`); `RunOperatorGovernanceDispositionService` | `AuditEventTypes.RunOperatorGovernanceDispositionRecorded` | RunId | `{ decision, rationale?, actorUserId, occurredUtc }` |
| Technology Ledger entry approval patch | `TechnologyLedgerController` (`PATCH /v1/runs/{runId}/technology-ledger/{entryId}`) | `AuditEventTypes.TechnologyLedgerEntryUpdated` | RunId | `{ entryId, role, status, isLocked }` |
| Architect one-click demo review | `ReviewsDemoController` (`POST /v1/reviews/demo`); `OperatorDemoReviewService` | `RunSubmitted`, `RunCompleted` (via service pipeline) | Tenant/Workspace/Project from ambient scope | Built-in flawed brief → finalized architecture package; controller `[MutatingAuditExcluded]` because service emits pipeline audit events |
| Demo sample run purge (sponsor unload) | `DemoController` (`POST /v1/demo/purge-sample`); `SampleRunPurgeService` | `SampleRunsPurged` (platform `dbo.PlatformAuditEvents`) | Tenant from ambient scope | `{ runsDeleted, trigger }` — same Development / `Demo:SaaSGuestSeedEnabled` guard as seed; controller action is allowlisted because the service emits the platform audit row |
| Architecture request soft-delete (DELETE alias of archive) | `RunsController` (`DELETE /v1/architecture/request/{requestId}`) | `ArchitectureRequestDeleted` | Tenant/Workspace/Project from ambient scope | `{ requestId }` |
| Architecture request restore (un-archive) | `RunsController` (`POST /v1/architecture/request/{requestId}/restore`) | `ArchitectureRequestRestored` | Tenant/Workspace/Project from ambient scope | `{ requestId }` |
| Architecture request draft (LLM field suggest, no persistence) | `RunsController` (`POST /v1/architecture/request/draft`); `ArchitectureRequestDraftService` | — | — | Read-auth + execute-auth gated LLM assist; returns suggested wizard chips only — **no** durable audit row (same class as `POST /v1/architecture/request/{requestId}/clone`) |
| Architecture request draft async (Tier C LLM suggest, no persistence) | `RunsController` (`POST /v1/architecture/request/draft/async`); `IAdvisoryDraftOperationAcceptor` | — | — | **202** + operation handle; poll `GET /v1/architecture/request/draft/async/{operationId}/result` — **no** durable audit row (`[MutatingAuditExcluded]` on controller; same advisory class as sync draft) |
| Wizard intake draft upsert (debounced operator convenience state) | `WizardIntakeDraftsController` (`PUT /v1/architecture/intake/wizard-draft/{wizardId}`) | — | — | Tenant-scoped server-side wizard state persistence — **no** durable audit row (`[MutatingAuditExcluded]` on controller; same convenience class as local draft debounce) |
| Architecture request create (async Tier C) | `RunsController` (`POST /v1/architecture/request/async`); `IArchitectureRunAsyncOperationAcceptor` | `RequestCreated` (worker after **202**; not on HTTP thread) | Tenant/Workspace/Project from ambient scope | `{ requestId }` — controller `[MutatingAuditExcluded]` so admit is not blocked by audit SQL on the 202 path |
| Architecture overview rewrite (advisory, no persistence) | `RunsController` (`POST /v1/architecture/request/draft/overview-rewrite`); `ArchitectureOverviewRewriteService` | — | — | Execute-auth gated LLM assist; returns rewritten overview text only — **no** durable audit row (`[MutatingAuditExcluded]` on controller) |
| Clarification answer rephrase (advisory, no persistence) | `RunsController` (`POST /v1/architecture/request/draft/clarification-answers/rephrase`); `ClarificationAnswerRephraseService` | — | — | Execute-auth gated LLM assist; returns humanized answer text only — **no** durable audit row (`[MutatingAuditExcluded]` on controller) |
| Structured brief suggestion explain (advisory, no persistence) | `RunsController` (`POST /v1/architecture/request/draft/suggestion/explain`); structured-brief explain service | — | — | Execute-auth gated LLM assist; returns explanation markdown only — **no** durable audit row (`[MutatingAuditExcluded]` on controller) |
| Architecture chat intake (NL parse to request shape, no persistence) | `RunsController` (`POST /v1/architecture/chat-intake`); `ChatIntakeParserService` | — | — | Execute-auth gated NL intake; returns parsed `ArchitectureRequest` only — **no** durable audit row (`[MutatingAuditExcluded]` on controller) |
| Architecture connector intake (Terraform/Git parse to request shape, no persistence) | `RunsController` (`POST /v1/architecture/connector-intake`); `ConnectorIntakeParserService` | — | — | Execute-auth gated connector intake; returns parsed `ArchitectureRequest` only — **no** durable audit row (`[MutatingAuditExcluded]` on controller) |
| Evidence document text extraction (PDF/DOCX advisory prefill, no persistence) | `EvidenceDocumentTextExtractionController` (`POST /v1/architecture/evidence/extract-text`); `DocumentTextExtractionService` | — | — | Execute-auth gated intake assist; returns extracted plain text only — **no** durable audit row (`[MutatingAuditExcluded]` on controller) |
| Holistic architecture critic (advisory LLM critique, no persistence) | `ExplanationController` (`POST /v1/explain/runs/{runId}/holistic-critic`); `HolisticCriticService` | — | RunId from route | Execute-auth gated unstructured critique; returns markdown narrative only — **no** durable audit row (`[MutatingAuditExcluded]` on controller) |
| Closed-loop architecture intelligence | `ArchitectureIntelligenceController` (`POST /v1/architecture-intelligence/run`; `POST /v1/architecture-intelligence/runs/{runId}/continue`; `POST /v1/architecture-intelligence/runs/{runId}/publish`; `POST /v1/architecture-intelligence/golden-test`) | `ArchitectureIntelligenceRunCompleted`, `ArchitectureIntelligenceGoldenTestCompleted` | Tenant/Workspace/Project from ambient scope | `{ runId, modelId?, elementCount?, findingCount?, passed? }` summary in `DataJson` |
| Socratic intake drafts (ADR 0048 / 0051) | `DraftRequestsController` (`POST /v1/architecture/draft`; `POST /v1/architecture/draft/{draftId}/abandon`; `POST /v1/architecture/draft/{draftId}/admit`; `POST /v1/architecture/draft/{draftId}/answer`; `POST /v1/architecture/draft/{draftId}/branch`; `POST /v1/architecture/draft/{draftId}/clone-snapshot`; `POST /v1/architecture/draft/{draftId}/reason`; `POST /v1/architecture/draft/{draftId}/reopen`; `POST /v1/architecture/draft/{draftId}/skip`; `POST /v1/architecture/draft/{draftId}/submit`) | `DraftIntakeCreated`, `DraftIntakePatched`, `DraftIntakeQuestionAnswered`, `DraftIntakeQuestionSkipped`, `DraftIntakeBranched`, `DraftIntakeReasoned`, `DraftIntakeReopened`, `DraftIntakeSnapshotCloned`, `DraftIntakeAdmissionEvaluated`, `DraftIntakeSubmitted`, `DraftIntakeAbandoned`, `DraftIntakeTerminalPurged` | Tenant/Workspace/Project from ambient scope | `{ draftId, sourceDraftId?, cloneDraftId?, status?, questionKey?, parentDraftId?, branchDraftId?, overrideKind? }` |
| Architecture draft work lease (ADR 0090 / LW-090) | `DraftRequestsController` (`POST /v1/architecture/draft/{draftId}/work-lease/acquire`; `POST /v1/architecture/draft/{draftId}/work-lease/heartbeat`; `DELETE /v1/architecture/draft/{draftId}/work-lease`; `POST /v1/architecture/draft/{draftId}/work-lease/steal`) | `ArchitectureWorkLeaseAcquired`, `ArchitectureWorkLeaseStolen` | Tenant/Workspace/Project from ambient scope | `{ draftId, architectureId?, holderUserId?, previousHolderUserId? }` — heartbeat extends TTL only (`[MutatingAuditExcluded]`); release is best-effort on workspace unmount (`[MutatingAuditExcluded]`) |
| Decision receipt export (ADR 0052) | `DraftRequestsController` (`GET /v1/architecture/draft/{draftId}/decision-receipt`); `ArtifactExportController` (`GET /v1/artifacts/runs/{runId}/decision-receipt`) | `DecisionReceiptExported` | RunId when run-scoped; otherwise draft scope | `{ draftId?, runId?, source }` |
| Finding-scoped Ask (conversation persist only) | `ArchitectureFindingAskController` (`POST /v1/architecture/finding/{findingId}/ask`); `IAskService.AskAboutFindingAsync` | `FindingAskConversationPersisted` | RunId from inspect read when available | `{ findingId, threadId, action: conversationPersisted }` — durable row after `IConversationService` persist; question/answer text excluded |
| Per-finding thumbs feedback (operator instrumentation) | `FindingFeedbackService.RecordAsync` via `RunsController` (`POST /v1/architecture/finding/{findingId}/feedback`); legacy alias `FindingFeedbackController` (`POST /v1/explain/runs/{runId}/findings/{findingId}/feedback`) | `FindingFeedbackRecorded` | RunId from request/route | `{ findingId, score, comment? }` — comment omitted on decision-grade findings (`commentOmitted: true`); append-only `dbo.FindingFeedback` row co-committed with Required audit on SQL UoW (**TB-956**) |
| Finding remediation assignee / due date update | `FindingRemediationAssignmentController` (`PUT /v1/findings/{findingId}/remediation-assignment`) | `FindingRemediationAssignmentUpdated` | RunId from request body | `{ findingId, assignedToUserId, remediationDueUtc }` |
| Finding mute / unmute (relational snapshot) | `FindingMuteController` (`POST /v1/findings/{findingId}/mute`; `DELETE /v1/findings/{findingId}/mute`) | `FindingMuted` on mute only | RunId from request body | `{ findingId, muteReason?, muteExpiresAtUtc? }` on mute; unmute is `[MutatingAuditExcluded]` (no dedicated audit event) |
| Grounded Ask SSE stream (conversation persist only) | `AskController` (`POST /v1/ask/stream`); `IAskService.AskStreamAsync` | — | — | Same persistence semantics as `POST /v1/ask` (conversation thread/messages via `IConversationService`); streams `text/event-stream` token/`done` events — **no** durable `IAuditService` row |
| Advisory scan lifecycle | `AdvisoryScanRunner` | `AdvisoryScanScheduled`, `AdvisoryScanExecuted`, `ArchitectureDigestGenerated`, … | varies by path | scan / digest payloads (JSON) |
| Advisory scheduling API | `AdvisorySchedulingController` | `AdvisoryScanScheduled` (and related) | per request | schedule metadata |
| Advisory API mutations | `AdvisoryController` | digest / scan event types; `RecommendationGenerated` + accept/reject/defer/implement | per action | per action |
| Digest delivery | `DigestDeliveryDispatcher` | `DigestDeliverySucceeded`, `DigestDeliveryFailed` | — | delivery metadata |
| Digest subscriptions API | `DigestSubscriptionsController` | `DigestSubscriptionCreated`, `DigestSubscriptionToggled` | — | subscription fields |
| Alert lifecycle | `AlertService` | `AlertTriggered`, `AlertAcknowledged`, `AlertResolved`, `AlertSuppressed` | — | alert ids / comments |
| Alert archive API | `AlertsController` (`PATCH /v1/alerts/{alertId}/archive`) | `AlertArchived` | RunId when present on alert | `{ alertId }` |
| Alert delivery | `AlertDeliveryDispatcher` | `AlertDeliverySucceeded`, `AlertDeliveryFailed` | — | routing metadata |
| Composite alerts | `CompositeAlertService` | `CompositeAlertTriggered`, `AlertSuppressedByPolicy` | — | rule / policy metadata |
| Alert rules API | `AlertRulesController` | `AlertRuleCreated` | — | rule summary |
| Composite rules API | `CompositeAlertRulesController` | `CompositeAlertRuleCreated` | — | rule summary |
| Alert routing API | `AlertRoutingSubscriptionsController` | `AlertRoutingSubscriptionCreated`, `AlertRoutingSubscriptionToggled` | — | channel metadata |
| Alert simulation API | `AlertSimulationController` | `AlertRuleSimulationExecuted`, `AlertRuleCandidateComparisonExecuted` | — | simulation parameters |
| Alert tuning API | `AlertTuningController` | `AlertThresholdRecommendationExecuted` | — | tuning context |
| Policy packs (host) | `PolicyPacksAppService` (`DELETE /v1/policy-packs/{policyPackId}`; `POST /v1/policy-packs/{policyPackId}/duplicate`) | `PolicyPackCreated`, `PolicyPackVersionPublished`, `PolicyPackAssigned`, `PolicyPackAssignmentCreated`, `PolicyPackAssignmentArchived`, `PolicyPackDuplicated` | — | pack / version ids; duplicate: `{ sourcePolicyPackId, duplicate.PolicyPackId }` |
| Policy pack content structural validation (no persistence) | `PolicyPacksController` (`POST /v1/policy-packs/validate`) | — | — | FluentValidation-only; **no** durable audit row (same class of read-path validation as dry-run probes that do not mutate tenant state) |
| Policy pack bulk dry-run (many runs, no persistence) | `PolicyPacksController` (`POST /v1/policy-packs/{policyPackId}/simulate-bulk`) | — | — | Read-auth gated what-if per run id; **no** durable audit row (same class as single-run dry-run probes) |
| Policy pack catalog hub (platform snapshots) | `PolicyPacksController` (`POST /v1/policy-packs/catalog/promote`, `POST /v1/policy-packs/catalog/demote`) | `PolicyPackCatalogPromoted`, `PolicyPackCatalogDemoted` | Tenant/Workspace/Project from ambient scope | promote: `policyPackCatalogEntryId`, `sourcePolicyPackId`, `snapshotVersion`; demote: `policyPackCatalogEntryId` |
| Policy pack assignment organization-required toggle | `PolicyPacksController` (`PUT /v1/policy-packs/assignments/{assignmentId}/organization-required`); `PolicyPackWorkflowFacade` | `PolicyPackAssignmentOrganizationRequiredChanged` | Tenant/Workspace/Project from ambient scope | `assignmentId`, `policyPackId`, `isOrganizationRequired` |
| Run coverage pack exclusion acknowledgement | `RunCoverageController` (`PUT /v1/runs/{runId}/coverage/acknowledgement`); `RunCoverageAcknowledgementService` | `RunCoverageAcknowledged` | RunId | `{ policyPackId, excluded, exclusionReason? }` per entry — controller `[MutatingAuditExcluded]` because service emits audit row |
| Governance resolution API | `GovernanceResolutionController` | `GovernanceResolutionExecuted`, `GovernanceConflictDetected` | — | resolution payload summary |
| Governance environment catalog replace | `GovernanceEnvironmentCatalogController` (`PUT /v1/governance/environment-catalog`) | `GovernanceEnvironmentCatalogReplaced` | Tenant/Workspace/Project from ambient scope | `environmentCount`, `transitionCount` |
| Governance workflow (approval / promote / activate) | `GovernanceWorkflowService` | `GovernanceApprovalSubmitted`, `GovernanceApprovalApproved`, `GovernanceApprovalRejected`, `GovernanceSelfApprovalBlocked` (segregation-of-duties block), `GovernanceManifestPromoted`, `GovernanceEnvironmentActivated` | RunId when parseable | ids, environments, manifest version (JSON); self-approval block includes `approvalRequestId`, `requestedBy`, `requestedByActorKey`, `attemptedReviewerBy`, `attemptedReviewerActorKey` |
| Governance mutation correction (append-only, original row unchanged) | `GovernanceController` (`POST /v1/governance/mutation-corrections`); `GovernanceMutationCorrectionService` | `GovernanceMutationCorrectionRecorded` | RunId when parseable | `{ correctionId, mutationKind, subjectId, runId, rationale, recordedAtUtc, recordedByUserId }` |
| Analytical coverage engineering review | `CoverageEngineeringController` (`POST /v1/internal/engineering/coverage-gaps/{caseId}/review`) | Scoped append-only engineering review, in the same transaction as the case change | Tenant/Workspace/Project and case ID | Authenticated reviewer and review disposition with rationale |
| Governance approval SLA breach | `ApprovalSlaMonitor` | `GovernanceApprovalSlaBreached` | — | `approvalRequestId`, `runId`, `requestedBy`, `slaDeadlineUtc`, `breachedByMinutes` |
| Governance policy-pack rule draft (LLM assist, no persistence) | `GovernanceController` (`POST /v1/governance/policy-pack/draft`); `PolicyPackDraftService` | — | — | Execute-auth gated LLM assist; returns suggested rule only — **no** durable audit row |
| Governance policy-pack generate (NL curated rules document, no persistence) | `GovernanceController` (`POST /v1/governance/policy-pack/generate`); `PolicyPackGeneratorService` | — | — | Execute-auth gated NL assist; returns curated rules document only — **no** durable audit row (`[MutatingAuditExcluded]` on controller) |
| Governance policy-pack dry-run (what-if) | `PolicyPackDryRunService` (`POST /v1/governance/policy-packs/{id}/dry-run`); `GovernanceController` (`POST /v1/governance/simulate`) | `GovernanceDryRunRequested` | Tenant/Workspace/Project from ambient scope | `{ policyPackId, proposedThresholdsRedacted (string — proposedThresholds JSON after `LlmPromptRedaction`), evaluatedRunIds[], deltaCounts: { evaluated, wouldBlock, wouldAllow, runMissing } }` — payload **must** flow through the redaction pipeline (PENDING_QUESTIONS Q37); read-auth gated, no real commit. |
| Governance coverage preview (read-only what-if) | `GovernanceCoverageController` (`POST /v1/governance/coverage/preview`); `CoveragePreviewService` | — | — | Read-auth gated coverage disclosure for proposed pack/threshold inputs — **no** durable audit row (`[MutatingAuditExcluded]` on controller) |
| Pre-commit synthetic simulation (what-if) | `GovernancePreCommitSimulationController` (`POST /v1/governance/pre-finalize/simulate`) | `GovernancePreCommitSimulationEvaluated` | RunId when parseable | `runId`, synthetic parameters, gate outcome summary (`blocked`, `warnOnly`, counts, sample blocking finding ids — no manifest commit) |
| Pre-finalize readiness (read-only unified gate contract) | `GovernancePreCommitSimulationController` (`GET /v1/governance/pre-finalize/readiness/{runId}`); `FinalizeReadinessService` | — | — | Read-auth gated composition of career-artifact, integrity, and scorecard gates — **no** durable audit row (`[MutatingAuditExcluded]` dry-run posture) |
| Realized value attestation upsert (tenant settings) | `GovernanceStickinessController` (`PUT /v1/governance/realized-value/attestation`); `RealizedValueAttestationService` | — | — | Attestation stored in tenant settings; **no** separate durable audit row in V1 (`[MutatingAuditExcluded]` on controller) |
| Architecture review recurrence schedule preview (no persistence) | `GovernanceStickinessController` (`POST /v1/governance/recurrence-schedules/preview-next-runs`) | — | — | Cron preview only — **no** durable audit row (`[MutatingAuditExcluded]` on controller) |
| User appearance preference upsert | `UserPreferencesController` (`PUT /v1/user/preferences/appearance`) | — | — | Personal appearance preference stored in `dbo.UserSettings`; **no** durable audit row (`[MutatingAuditExcluded]` on controller) |
| User first-session purpose preference upsert | `UserPreferencesController` (`PUT /v1/user/preferences/first-session-purpose`) | — | — | Personal live-workspace vs Training choice stored in `dbo.UserSettings`; **no** durable audit row (`[MutatingAuditExcluded]` on controller) |
| User cloud platform scope preference upsert | `UserPreferencesController` (`PUT /v1/user/preferences/cloud-platforms`) | — | — | Personal cloud platform scope stored in `dbo.UserSettings`; **no** durable audit row (`[MutatingAuditExcluded]` on controller) |
| User Where to go next visibility preference upsert | `UserPreferencesController` (`PUT /v1/user/preferences/where-to-go-next`) | — | — | Personal Where to go next strip visibility stored in `dbo.UserSettings`; **no** durable audit row (`[MutatingAuditExcluded]` on controller) |
| User sample reviews on Overview visibility preference upsert | `UserPreferencesController` (`PUT /v1/user/preferences/sample-reviews-on-overview`) | — | — | Personal sample-reviews-on-Overview visibility stored in `dbo.UserSettings`; **no** durable audit row (`[MutatingAuditExcluded]` on controller) |
| User professional workbench preference upsert | `UserPreferencesController` (`PUT /v1/user/preferences/professional-workbench`) | — | — | Personal professional workbench layout preference stored in `dbo.UserSettings`; **no** durable audit row (`[MutatingAuditExcluded]` on controller) |
| User IANA time zone preference upsert | `UserPreferencesController` (`PUT /v1/user/preferences/time-zone`) | — | — | Personal IANA time zone stored in `dbo.UserSettings`; **no** durable audit row (`[MutatingAuditExcluded]` on controller) |
| User workspace mode preference upsert | `UserPreferencesController` (`PUT /v1/user/preferences/workspace-mode`) | — | — | Personal Guided/Working workspace mode stored in `dbo.UserSettings`; **no** durable audit row (`[MutatingAuditExcluded]` on controller) |
| User workspace-mode graduation-offer preference upsert | `UserPreferencesController` (`PUT /v1/user/preferences/workspace-mode-graduation-offer`) | — | — | Personal workspace-mode graduation-offer state stored in `dbo.UserSettings`; **no** durable audit row (`[MutatingAuditExcluded]` on controller) |
| User ROI loaded hourly cost preference upsert | `UserPreferencesController` (`PUT /v1/user/preferences/roi-loaded-hourly-cost`) | — | — | Personal ROI loaded hourly cost (USD) stored in `dbo.UserSettings`; **no** durable audit row (`[MutatingAuditExcluded]` on controller) |
| User findings visibility preference upsert | `UserPreferencesController` (`PUT /v1/user/preferences/findings-visibility`) | — | — | Personal findings visibility toggles stored in `dbo.UserSettings`; **no** durable audit row (`[MutatingAuditExcluded]` on controller) |
| User Working desk continuity preference upsert | `UserPreferencesController` (`PUT /v1/user/preferences/desk-continuity`) | — | — | Personal Working desk continuity stored in `dbo.UserSettings`; **no** durable audit row (`[MutatingAuditExcluded]` on controller) |
| User Working Career vs Rehearsal door preference upsert | `UserPreferencesController` (`PUT /v1/user/preferences/working-career-rehearsal-door`) | — | — | Personal Working Career/Rehearsal door stored in `dbo.UserSettings`; **no** durable audit row (`[MutatingAuditExcluded]` on controller) |
| User Working workspace continuity preference upsert | `UserPreferencesController` (`PUT /v1/user/preferences/working-workspace-continuity`) | — | — | Personal Working pins and recents stored in `dbo.UserSettings`; **no** durable audit row (`[MutatingAuditExcluded]` on controller) |
| Outbound webhook URL probe (no persistence) | `OutboundWebhookDryRunController` (`POST /v1/webhooks/dry-run`); `BillingCheckoutController` (`POST /v1/tenant/billing/marketplace/webhook-test`) | `OutboundWebhookDryRunProbeExecuted` | — | Target authority/path and scheme only (no query string), `hasSharedSecret` flag, transport/status — **no** shared secret or response body in payload |
| Synthetic `AuthorityRunCompleted` webhook simulation (no persistence) | `WebhookSimulationController` (`POST /v1/integrations/webhooks/simulate`) | `WebhookAuthorityRunCompletedSimulationExecuted` | — | Target authority/path and scheme only (no query string), `hasSharedSecret` flag, transport/status — **no** shared secret or response body in payload |
| Alert-routing webhook subscription connectivity test | `WebhooksController` (`POST /v1/webhooks/subscriptions/{subscriptionId}/test`); legacy alias `WebhookConnectionsController` (`POST /v1/integrations/webhooks/{routingSubscriptionId}/test`) | `AlertRoutingWebhookPingExecuted` | — | Subscription id, transport outcome, HTTP status code — **no** destination URL or response body in payload |
| Pre-commit governance warn | `ArchitectureRunCommitOrchestrator` | `GovernancePreCommitWarned` | RunId when parseable | `reason`, `warnings`, `blockingFindingIds`, `policyPackId`, `minimumBlockingSeverity` |
| Recommendation learning rebuild | `RecommendationLearningController` (`POST /v1/recommendation-learning/rebuild`) | `RecommendationLearningProfileRebuilt` | — | profile id |
| Recommendation learning preview (no persistence) | `RecommendationLearningController` (`POST /v1/recommendation-learning/preview`) | `RecommendationLearningPreviewRequested` | — | `{ correlationId, eligibleRecordCount }` — candidate profile only; not activated |
| Recommendation learning rollback | `RecommendationLearningController` (`POST /v1/recommendation-learning/rollback`) | `RecommendationLearningProfileRolledBack` | — | `{ sourceProfileId, reason, generatedUtc, correlationId }` |
| MCP read-only retrieval tools (HTTP bridge until Streamable HTTP membrane; RAG-V1.1-002) | `McpRetrievalToolsController` (`POST /v1/mcp/retrieval/policy-pack-search`, `POST /v1/mcp/retrieval/prior-decision-search`, `POST /v1/mcp/retrieval/price-row-lookup`); `RetrievalTools` | — | Tenant/Workspace/Project from ambient scope | Scoped search/lookup only — **no** durable audit row (`[MutatingAuditExcluded]` on controller) |
| Product learning pilot signal captured | `ProductLearningController` (`POST /v1/product-learning/signals`) | `ProductLearningPilotSignalRecorded` | Tenant/Workspace/Project from ambient scope | `{ subjectType, disposition, patternKey? }` — `ArtifactHint`, `CommentShort`, and `DetailJson` are **not** included to avoid logging free-form user text |
| 59R planning drafts materialized (ranked pilot feedback) | `LearningController` (`POST /v1/learning/planning/materialize`) | `ProductLearningPlanningMaterialized` | Tenant/Workspace/Project from ambient scope | `{ sinceUtc, maxPlansToMaterialize, themesInserted, plansInserted, skippedExistingThemeKeys, signalLinksInserted }` — mirrors JSON response counters |
| Artifact / bundle / run / Terraform advisory export download | `ArtifactExportController` | `ArtifactDownloaded`, `BundleDownloaded`, `RunExported`, `RunExportLineageVerified`, `TerraformAdvisoryExportDownloaded` | RunId (+ artifact when applicable) | format, byte counts, etc. |
| Run export lineage verify (read-only hash vs commit anchor) | `ArtifactExportController` | `RunExportLineageVerified` | RunId, ManifestId when known | `status` (Match/Mismatch/NotAttested), `committedHash`, `recomputedHash` |
| Run export ZIP push to customer Azure Blob (SAS) | `RunExportBlobPushService` (queued from `ArtifactExportController`) | `RunExportBlobPushSucceeded`, `RunExportBlobPushFailed` | RunId | `statusCode`, `bytes` on HTTP outcome; `{ error }` on thrown exception |
| Architecture analysis report (primary JSON build) | `AnalysisReportsController` | `ArchitectureAnalysisReportGenerated` | RunId when parseable | section flags, `manifestVersion`, `warningCount` |
| Bulk findings CSV export | `RunQueryController` (`GET …/architecture/run/{runId}/findings/export/csv`) | `FindingsListAccessed` | RunId when route id parses as GUID | `{ format: csv, findingCount }` |
| Architecture DOCX exports (package download; consulting analysis metadata row; async DOCX jobs) | `DocxExportController`; `RunExportAuditService` (sync consulting + async DOCX via `BackgroundJobWorkUnitExecutor` — co-commits `RunExportRecords` + Required audit on SQL UoW; not export-replay persist) | `ArchitectureDocxExportGenerated` | RunId, ManifestId when known | `runId`, `compareWithRunId` / `exportRecordId` / `exportType`, `notes` (`byteCount=…` on async) |
| Architecture request file import (TOML/JSON draft) | `ImportRequestFileService` (`POST …/architecture/request/import`, `ImportRequestFileController`) | `RequestFileImported` | Tenant/Workspace/Project from ambient scope | `importId`, `requestId`, `format`, `sourceFileName` (JSON payload); correlation id when HTTP trace present |
| Azure extractor ZIP ingest | `AzureExtractorIngestService` (`POST …/azure-extractor/upload`, `AzureExtractorUploadController`) | `AzureExtractorPackageUploaded`, `AzureExtractorPackageParseFailed`, `AzureExtractorPackageSchemaRejected`, `AzureExtractorPackageIngestSucceeded` | Tenant/Workspace/Project; optional `RunId` on success event | `originalFileName`, `sizeBytes` on upload; `reason` on failures; `packageId` plus citation summary on success |
| Azure extractor ZIP download | `AzureExtractorUploadController` (`GET …/azure-extractor/packages/{packageId}`) | `AzureExtractorPackageDownloaded` | Tenant/Workspace/Project; optional `RunId` | `packageId`, `runId`, `originalFileName`, `sizeBytes` |
| AWS cloud inventory ZIP ingest | `CloudInventoryExtractorIngestService` (`POST /v1/extractor/aws/upload`, `CloudInventoryExtractorUploadController`) | `CloudInventoryExtractorPackageUploaded`, `CloudInventoryExtractorPackageParseFailed`, `CloudInventoryExtractorPackageSchemaRejected`, `CloudInventoryExtractorPackageIngestSucceeded` | Tenant/Workspace/Project; optional `RunId` on success event | `cloudProvider`, `originalFileName`, `sizeBytes` on upload; `reason` on failures; `packageId` on success |
| GCP cloud inventory ZIP ingest | `CloudInventoryExtractorIngestService` (`POST /v1/extractor/gcp/upload`, `CloudInventoryExtractorUploadController`) | `CloudInventoryExtractorPackageUploaded`, `CloudInventoryExtractorPackageParseFailed`, `CloudInventoryExtractorPackageSchemaRejected`, `CloudInventoryExtractorPackageIngestSucceeded` | Tenant/Workspace/Project; optional `RunId` on success event | `cloudProvider`, `originalFileName`, `sizeBytes` on upload; `reason` on failures; `packageId` on success |
| AWS cloud inventory ZIP download | `CloudInventoryExtractorUploadController` (`GET /v1/extractor/aws/packages/{packageId}`) | `CloudInventoryExtractorPackageDownloaded` | Tenant/Workspace/Project; optional `RunId` | `cloudProvider`, `packageId`, `runId`, `originalFileName`, `sizeBytes` |
| GCP cloud inventory ZIP download | `CloudInventoryExtractorUploadController` (`GET /v1/extractor/gcp/packages/{packageId}`) | `CloudInventoryExtractorPackageDownloaded` | Tenant/Workspace/Project; optional `RunId` | `cloudProvider`, `packageId`, `runId`, `originalFileName`, `sizeBytes` |
| AWS cloud inventory chunked chunk upload | `CloudInventoryExtractorUploadController` (`PUT /v1/extractor/aws/upload-sessions/{sessionId}/chunks/{chunkIndex}`) | — (chunk staging only; session start audited separately) | Tenant/Workspace/Project | `sessionId`, `chunkIndex` |
| GCP cloud inventory chunked chunk upload | `CloudInventoryExtractorUploadController` (`PUT /v1/extractor/gcp/upload-sessions/{sessionId}/chunks/{chunkIndex}`) | — (chunk staging only; session start audited separately) | Tenant/Workspace/Project | `sessionId`, `chunkIndex` |
| AWS cloud inventory chunked assemble + ingest | `CloudInventoryExtractorUploadController` (`POST /v1/extractor/aws/upload-sessions/{sessionId}/complete`; `CloudInventoryExtractorIngestService`) | `CloudInventoryExtractorPackageUploaded`, `CloudInventoryExtractorPackageParseFailed`, `CloudInventoryExtractorPackageSchemaRejected`, `CloudInventoryExtractorPackageIngestSucceeded` | Tenant/Workspace/Project; optional `RunId` on success | Same ingest pipeline as single-shot ZIP (`cloudProvider`, `sessionId`, optional `runId`) |
| GCP cloud inventory chunked assemble + ingest | `CloudInventoryExtractorUploadController` (`POST /v1/extractor/gcp/upload-sessions/{sessionId}/complete`; `CloudInventoryExtractorIngestService`) | `CloudInventoryExtractorPackageUploaded`, `CloudInventoryExtractorPackageParseFailed`, `CloudInventoryExtractorPackageSchemaRejected`, `CloudInventoryExtractorPackageIngestSucceeded` | Tenant/Workspace/Project; optional `RunId` on success | Same ingest pipeline as single-shot ZIP (`cloudProvider`, `sessionId`, optional `runId`) |
| ITSM outbound live connectivity probe | `ItsmIntegrationHealthController` (`POST /v1/integrations/itsm/health/probe`) | — (`[MutatingAuditExcluded]` read-only vendor ping; no persisted state change) | Tenant/Workspace/Project | Jira / ServiceNow probe outcomes in HTTP response only |
| Tenant sponsor digest preferences upsert | `TenantSponsorDigestPreferencesController` (`POST /v1/tenant/sponsor-digest-preferences`) | `SponsorDigestPreferencesUpdated` | Tenant from ambient scope | `emailEnabled`, `dayOfWeek`, `hourOfDay`, recipient count |
| Agent model catalog entry upsert | `AdminAgentModelCatalogController` (`PUT /v1/admin/agent-model-catalog/{aliasId}`) | `ModelCatalogEntryCreated`, `ModelCatalogEntryUpdated` | Tenant/Workspace/Project from ambient scope | `aliasId`, `lifecycle` |
| Agent model catalog evaluation record | `AdminAgentModelCatalogController` (`POST /v1/admin/agent-model-catalog/{aliasId}/evaluations/{taskType}/record`; `AgentModelCatalogEvaluationRecorder`) | `ModelCatalogEvaluationRecorded` | Tenant/Workspace/Project from ambient scope | `aliasId`, `taskType`, `evaluationState` |
| Agent model catalog provider quality override | `AdminAgentModelCatalogController` (`PUT /v1/admin/agent-model-catalog/provider-quality/override`; `PlatformAuditRepository`) | `AiProviderQualityOverrideRequested` | Platform operator; global catalog (empty tenant scope) | `providerId`, `modelId`, `modelVersion`, `allow`, `durationMinutes`, `reason` |
| Agent model catalog faithfulness harness import | `AdminAgentModelCatalogController` (`POST /v1/admin/agent-model-catalog/{aliasId}/evaluations/import-faithfulness-harness`; `AgentModelCatalogFaithfulnessHarnessImporter`) | `ModelCatalogEvaluationRecorded` | Tenant/Workspace/Project from ambient scope | `aliasId`, harness import evidence |
| Platform bundled policy pack activation toggle | `AdminPlatformBundledPolicyPacksController` (`PUT /v1/admin/platform-bundled-policy-packs/{bundleContentFile}/activation`) | `PlatformBundledPolicyPackActivationChanged` | Operator RBAC; platform catalog surface | `bundleContentFile`, `displayName`, `isGloballyActive` |
| Chunked Azure extractor ingest session started | `AzureExtractorUploadController` (`POST …/azure-extractor/upload-sessions`; `AzureExtractorChunkedUploadService`) | `AzureExtractorPackageChunkSessionStarted` | Tenant/Workspace/Project | `sessionId`, `fileName`, `totalChunks`, `totalBytes`, `maxChunkBytes` |
| Tier 2 hosted Azure extractor configured (customer SP + subscription scope via WIF) | `HostedAzureExtractorAdminController` (`POST /v1/admin/azure-extractor/hosted/configure`); `Tier2ConnectionController` (`POST /v1/azure-extractor/connections`) | `IntegrationHostedAzureExtractorConfigured` | Tenant/Workspace/Project from ambient scope | `{ subscriptionId, customerTenantId, customerAppId, includeCost }` — **no** customer secrets stored |
| Tier 2 hosted Azure extractor collection run | `HostedAzureExtractorRunController` (`POST /v1/admin/azure-extractor/hosted/run`); `AzureExtractorIngestService` | `AzureExtractorPackageUploaded`, `AzureExtractorPackageParseFailed`, `AzureExtractorPackageSchemaRejected`, `AzureExtractorPackageIngestSucceeded` | Tenant/Workspace/Project; optional `RunId` on success event | Hosted collect → same ingest audit pipeline as ZIP upload (`[MutatingAuditExcluded]` on controller) |
| Tier 2 hosted AWS extractor connected (IAM role ARN + OIDC federation metadata) | `AwsTier2ConnectionController` (`POST /v1/aws-extractor/connections`) | `CloudConnectionAwsConnected` | Tenant/Workspace/Project from ambient scope | `{ connectionId, accountId, region, roleArn }` — **no** long-lived access keys stored |
| Tier 2 hosted AWS extractor disconnected | `AwsTier2ConnectionController` (`DELETE /v1/aws-extractor/connections/{connectionId}`) | `CloudConnectionAwsDisconnected` | Tenant/Workspace/Project from ambient scope | `{ connectionId }` |
| Tier 2 hosted AWS extractor collection run | `HostedAwsExtractorRunController` (`POST /v1/admin/aws-extractor/hosted/run`); `HostedAwsExtractorRunService` | `CloudConnectionAwsPolled`, `CloudInventoryExtractorPackageUploaded`, `CloudInventoryExtractorPackageParseFailed`, `CloudInventoryExtractorPackageSchemaRejected`, `CloudInventoryExtractorPackageIngestSucceeded` | Tenant/Workspace/Project; optional `RunId` on success event | Hosted collect → AWS inventory ingest pipeline (`[MutatingAuditExcluded]` on controller) |
| Tier 2 hosted GCP extractor connected (Workload Identity Pool provider + service account metadata) | `GcpTier2ConnectionController` (`POST /v1/gcp-extractor/connections`) | `CloudConnectionGcpConnected` | Tenant/Workspace/Project from ambient scope | `{ connectionId, projectId, workloadIdentityPoolProvider, serviceAccountEmail }` — **no** service-account JSON keys stored |
| Tier 2 hosted GCP extractor disconnected | `GcpTier2ConnectionController` (`DELETE /v1/gcp-extractor/connections/{connectionId}`) | `CloudConnectionGcpDisconnected` | Tenant/Workspace/Project from ambient scope | `{ connectionId }` |
| Tier 2 hosted GCP extractor collection run | `HostedGcpExtractorRunController` (`POST /v1/admin/gcp-extractor/hosted/run`); `HostedGcpExtractorRunService` | `CloudConnectionGcpPolled`, `CloudInventoryExtractorPackageUploaded`, `CloudInventoryExtractorPackageParseFailed`, `CloudInventoryExtractorPackageSchemaRejected`, `CloudInventoryExtractorPackageIngestSucceeded` | Tenant/Workspace/Project; optional `RunId` on success event | Hosted collect → GCP inventory ingest pipeline (`[MutatingAuditExcluded]` on controller) |
| Azure inventory snapshot header (infra-evidence plane) | `AzureInventorySnapshotHeaderService` (ingest pipeline after extractor package success) | `AzureInventorySnapshotCreated`, `AzureInventorySnapshotFailed` | Tenant/Workspace/Project from ambient scope | `snapshotId`, `packageId`, subscription scope |
| Azure inventory snapshot delete (infra-evidence plane) | `InfraEvidenceSnapshotsController` (`DELETE /v1/infra-evidence/snapshots/{snapshotId}`); `AzureInventorySnapshotDeleteService` | `AzureInventorySnapshotDeleted` | Tenant/Workspace/Project from ambient scope | `{ snapshotId }` — blocked when bound to architecture, referenced by audit evidence, or referenced by remediation instance |
| Azure inventory baseline designation (infra-evidence plane) | `InfraEvidenceInventoryController` (`POST /v1/infra-evidence/azure-inventory/baselines`); `AzureInventoryBaselineService` | — | — | Tenant-scoped inventory metadata — **no** durable audit row (`[MutatingAuditExcluded]` on controller) |
| Infra-evidence Ask grounding (read-only structured rows) | `InfraEvidenceAskController` (`POST /v1/infra-evidence/ask`); `IInfraEvidenceAskGroundingService` | — | — | Read-auth gated grounding over structured evidence rows with citations; **no** durable audit row (`[MutatingAuditExcluded]` on controller) |
| Azure inventory drift approval (infra-evidence plane) | `InfraEvidenceInventoryController` (`POST /v1/infra-evidence/azure-inventory/diffs/{diffId}/drift-approvals`); `AzureInventoryDriftApprovalService` | — | — | Drift approval records carry approver, reason, and ticket reference inline — **no** durable audit row (`[MutatingAuditExcluded]` on controller) |
| Azure inventory diff narrative (infra-evidence plane) | `InfraEvidenceInventoryController` (`POST /v1/infra-evidence/azure-inventory/diffs/{diffId}/narratives`); `AzureInventoryDiffNarrativeService` | — | — | Persisted `AiInference` artifacts with cited change ids — **no** durable audit row (`[MutatingAuditExcluded]` on controller) |
| Structured architecture diagram ingest (infra-evidence plane) | `ArchitectureDiagramIngestController` (`POST /v1/architecture/runs/{runId}/diagrams/ingest`); `StructuredDiagramIngestService` | — | RunId | Persisted `ArchitectureDiagramModel` per run — **no** durable audit row (`[MutatingAuditExcluded]` on controller) |
| Diagram-to-inventory reconciliation (infra-evidence plane) | `ArchitectureDiagramReconciliationController` (`POST /v1/architecture/runs/{runId}/diagrams/reconcile`); `DiagramInfrastructureReconciliationService` | — | RunId | Deterministic correspondence rows per run and snapshot — **no** durable audit row (`[MutatingAuditExcluded]` on controller) |
| Infrastructure diagram comparison (infra-evidence plane) | `InfrastructureDiagramComparisonsController` (`POST /v1/infrastructure/diagram-comparisons`); `IInfrastructureDiagramComparisonService` | — | Tenant/Workspace/Project from ambient scope | Snapshot-scoped diagram comparison rows — **no** durable audit row (`[MutatingAuditExcluded]` on controller) |
| Infrastructure diagram comparison node mapping (infra-evidence plane) | `InfrastructureDiagramComparisonsController` (`PUT /v1/infrastructure/diagram-comparisons/{comparisonId}/node-mappings`); `IInfrastructureDiagramComparisonService` | — | Tenant/Workspace/Project from ambient scope | Architect-confirmed node mapping refresh — **no** durable audit row (`[MutatingAuditExcluded]` on controller) |
| Sealed diagram documentation decision (infra-evidence plane) | `ArchitectureDiagramReconciliationController` (`PUT /v1/architecture/runs/{runId}/diagrams/documentation-decisions`); `DiagramInfrastructureReconciliationService` | — | RunId | Operator disposition for a sealed diagram gap — **no** durable audit row (`[MutatingAuditExcluded]` on controller) |
| Infrastructure diagram comparison documentation decision (infra-evidence plane) | `InfrastructureDiagramComparisonsController` (`PUT /v1/infrastructure/diagram-comparisons/{comparisonId}/documentation-decisions`); `IInfrastructureDiagramComparisonService` | — | Tenant/Workspace/Project from ambient scope | Operator disposition for a diagram gap — **no** durable audit row (`[MutatingAuditExcluded]` on controller) |
| Vision architecture diagram ingest (infra-evidence plane) | `ArchitectureDiagramVisionIngestController` (`POST /v1/architecture/runs/{runId}/diagrams/vision-ingest`); `VisionDiagramIngestService` | — | RunId | AI-interpreted `ArchitectureDiagramModel` per run — **no** durable audit row (`[MutatingAuditExcluded]` on controller) |
| Operational security finding ingest (infra-evidence plane) | `OperationalSecurityFindingsController` (`POST /v1/operational-security/findings/ingest`); `OperationalSecurityFindingIngestService` | `OperationalSecurityFindingIngested`, `OperationalSecurityFindingDeduplicated` | Tenant/Workspace/Project from ambient scope | `{ findingId, sourceFindingId, provider }` — **Required**; controller `[MutatingAuditExcluded]` because service co-commits dbo mutates with audit on SQL UoW (**TB-956**) |
| Authorized malicious-dependency evidence assessment and ingest (infra-evidence plane) | `MaliciousDependencyAuthorizedEvidenceController` (`POST /v1/operational-security/malicious-dependency/assess-ingest`); `MaliciousDependencyAuthorizedEvidenceService` delegates accepted findings to `OperationalSecurityFindingIngestService` | `OperationalSecurityFindingIngested`, `OperationalSecurityFindingDeduplicated` | Tenant/Workspace/Project from ambient scope | Accepted findings use the standard ingestion audit events. Rejected or no-finding requests do not write a finding. The controller does not duplicate the service's audit events. |
| Authorized malicious-dependency pre-install evaluation (infra-evidence plane) | `MaliciousDependencyAuthorizedEvidenceController` (`POST /v1/operational-security/malicious-dependency/pre-install-gate`); `IMaliciousDependencyPreInstallGateService` | — | Tenant/Workspace/Project from ambient scope | Evaluation-only. No durable tenant mutations or controller audit event (`[MutatingAuditExcluded]`). |
| Operational security finding lookup (infra-evidence plane) | `OperationalSecurityFindingsController` (`POST /v1/operational-security/findings/lookup`); `IOperationalSecurityFindingRepository` | — | Tenant/Workspace/Project from ambient scope | Read-only batch natural-key lookup by source system + source finding id (`findingId` / status) — **no** durable audit row (`[MutatingAuditExcluded]` on controller) |
| Remediation pattern draft create (infra-evidence plane) | `RemediationPatternsController` (`POST /v1/operational-security/remediation-patterns/draft`); `RemediationPatternService` | — | — | Tenant-scoped pattern registry metadata — **no** durable audit row (`[MutatingAuditExcluded]` on controller) |
| Remediation pattern import (infra-evidence plane) | `RemediationPatternsController` (`POST /v1/operational-security/remediation-patterns/import/yaml`, `POST /v1/operational-security/remediation-patterns/import/json`, `POST /v1/operational-security/remediation-patterns/import/bulk`); `RemediationPatternService` | — | — | Bulk/YAML/JSON pattern import — **no** durable audit row (`[MutatingAuditExcluded]` on controller) |
| Remediation pattern lifecycle transitions (infra-evidence plane) | `RemediationPatternsController` (`POST /v1/operational-security/remediation-patterns/{patternId}/submit`, `POST /v1/operational-security/remediation-patterns/{patternId}/approve`, `POST /v1/operational-security/remediation-patterns/{patternId}/deprecate`, `POST /v1/operational-security/remediation-patterns/{patternId}/retire`); `RemediationPatternService` | — | — | Version status transitions with SoD in service layer — **no** durable audit row (`[MutatingAuditExcluded]` on controller) |
| Remediation wave create (infra-evidence plane) | `RemediationWavesController` (`POST /v1/operational-security/remediation-waves`); `RemediationWaveService` | — | — | Tenant-scoped wave orchestration metadata — **no** durable audit row (`[MutatingAuditExcluded]` on controller) |
| Remediation prioritization weights upsert (infra-evidence plane) | `RemediationPrioritizationController` (`PUT /v1/operational-security/remediation-prioritization/weights`); `RemediationPrioritizationService` | — | — | Tenant-scoped ranking weights — **no** durable audit row (`[MutatingAuditExcluded]` on controller) |
| Operational finding remediation pattern match (infra-evidence plane) | `InfraEvidenceOperationalFindingRemediationController` (`POST /v1/infra-evidence/operational-findings/{findingId}/match`); `IRemediationPatternMatcherService` | — | — | Structured pattern match evaluation only — **no** durable audit row (`[MutatingAuditExcluded]` on controller) |
| Remediation instance lifecycle (infra-evidence plane) | `RemediationInstancesController` (`POST /v1/infra-evidence/remediation-instances`, `POST /v1/infra-evidence/remediation-instances/{instanceId}/preflight`, `POST /v1/infra-evidence/remediation-instances/{instanceId}/approve`, `POST /v1/infra-evidence/remediation-instances/{instanceId}/assign-wave`, `POST /v1/infra-evidence/remediation-instances/{instanceId}/verify`, `POST /v1/infra-evidence/remediation-instances/{instanceId}/close`); `RemediationInstanceService` | `RemediationInstanceCreated`, `RemediationInstanceExecuted`, `RemediationInstanceClosed` | Tenant/Workspace/Project from ambient scope | Instance id + lifecycle transition — service emits durable audit rows; controller `[MutatingAuditExcluded]` |
| Remediation change-implemented attestation (infra-evidence plane) | `RemediationInstancesController` (`POST /v1/infra-evidence/remediation-instances/{instanceId}/attest-change-implemented`); `RemediationInstanceService` | — | Tenant/Workspace/Project from ambient scope | Persists `ChangeImplementedUtc` on the instance between execute and verify — **no** durable audit row (`[MutatingAuditExcluded]` on controller) |
| SecureNow question dispositions (infra-evidence plane) | `InfraEvidenceSecureNowQuestionsController` (`POST /v1/infra-evidence/snapshots/{snapshotId}/questions/answer`, `POST /v1/infra-evidence/snapshots/{snapshotId}/questions/ignore`, `POST /v1/infra-evidence/snapshots/{snapshotId}/questions/reopen`); `SecureNowQuestionDispositionService` | `SecureNowQuestionDisposition.Answered`, `SecureNowQuestionDisposition.Ignored`, `SecureNowQuestionDisposition.Reopened` (**Required**; same-TX with enlisted disposition MERGE when SQL UoW can enlist — see `SAME_TX_GOVERNANCE_AUDIT_DESIGN.md`; InMemory / `SupportsExternalTransaction == false`: disposition commit then post-commit Required audit — sequential residual) | Tenant/Workspace/Project from ambient scope | `{ snapshotId, dispositionId, subscriptionId, resourceId, questionKey, reason }` — controller `[MutatingAuditExcluded]` because service emits audit rows |
| SecureNow collection run trigger (infra-evidence plane) | `CollectionRunsController` (`POST /v1/collection-runs:trigger`, `POST /v1/collection-runs/~/v1/collection-runs:trigger`); `CollectionRunTriggerService` | `SecureNowCollectionRunTriggered` | Tenant/Workspace/Project from ambient scope | `{ runId, scheduleId?, subscriptionIds }` — controller `[MutatingAuditExcluded]` because service emits audit rows |
| Advisory diagram comparison (infra-evidence plane) | `InfrastructureDiagramComparisonsController` (`POST /v1/infrastructure/diagram-comparisons`, `PUT /v1/infrastructure/diagram-comparisons/{comparisonId}/node-mappings`); `IInfrastructureDiagramComparisonService` | — | Tenant/Workspace/Project from ambient scope | Deterministic correspondence rows per snapshot plus architect-confirmed node mappings — **no** durable audit row (`[MutatingAuditExcluded]` on controller) |
| Operator inferred connection confirm/dismiss (infra-evidence plane) | `InfraEvidenceOperatorInferredConnectionsController` (`POST /v1/infra-evidence/snapshots/{snapshotId}/operator-inferred-connections/confirm`, `POST /v1/infra-evidence/snapshots/{snapshotId}/operator-inferred-connections/dismiss`); `OperatorInferredConnectionService` | `OperatorInferredConnectionConfirmed`, `OperatorInferredConnectionDismissed` (**Required**) | Tenant/Workspace/Project from ambient scope | `{ connectionId, snapshotId, ruleName?, toHost?, toCatalog? }` — controller `[MutatingAuditExcluded]` because service emits audit rows; SQL co-commits status UPDATE + Required audit (INV-003 / TB-956) |
| Internal cross-tenant analytics rollup refresh (operator) | `InternalCrossTenantAnalyticsController` (`POST /v1/internal/analytics/cross-tenant/daily/refresh`) | `InternalCrossTenantRollupRefreshed` | Operator RBAC; non-tenant aggregate surface | `{ rollupDate }` (UTC calendar day string) |
| Tenant value report DOCX (sync or async completion) | `ValueReportController` (`POST /v1/value-report/generate`, `POST /v1/value-report/{tenantId}/generate`); `InMemoryValueReportJobQueue` (async completion) | `ValueReportGenerated` | Tenant/Workspace/Project from ambient scope | `tenantId`, `from`, `to`, `byteCount`, `asyncJob` (JSON); async jobs also include `jobId` |
| Replay export persisted as new row | `ExportsController` (replay POST + metadata POST when `RecordReplayExport`) | `ReplayExportRecorded` | RunId when parseable | `sourceExportRecordId`, `recordedReplayExportRecordId`, `runId` |
| Comparison summary persisted (export diff) | `ExportsController` (`POST .../run/exports/compare/summary`, `persist: true`) | `ComparisonSummaryPersisted` | RunId when parseable | `comparisonId`, `sourceExportRecordId`, `leftExportRecordId`, `rightExportRecordId` |
| End-to-end comparison persisted | `ComparisonAuditService` (`RunComparisonController` `POST .../run/compare/end-to-end/summary`, `persist: true`) | `EndToEndComparisonPersisted` | RunId when left/right parseable | `comparisonRecordId`, `leftRunId`, `rightRunId`, `comparisonType` |
| Comparison replay persisted (new immutable row) | `ComparisonAuditService` (`ComparisonReplayService` when `PersistReplay`) | `ComparisonReplayPersisted` | RunId when left/right parseable | `comparisonRecordId`, `sourceComparisonRecordId`, `leftRunId`, `rightRunId`, `comparisonType` |
| Golden manifest superseded (finalize orphan Active cleanup) | `ManifestFinalizationService` (after successful finalize SQL includes transition in outer txn; legacy path runs supersede after `dbo.Runs` commit) | `ManifestSuperseded` | RunId + superseded `ManifestId` on each row | `{ supersedingManifestId, runId, reason }` — emitted once per superseded manifest (`reason`: `unreferenced_after_finalize`) |
| Data archival host failure | `DataArchivalHostIteration` | `DataArchivalHostLoopFailed` | — | exception summary |
| OpenAI circuit breaker | `CircuitBreakerAuditBridge` (wired from `CircuitBreakerGate`) | `CircuitBreakerStateTransition`, `CircuitBreakerRejection`, `CircuitBreakerProbeOutcome` | Tenant/Workspace/Project from ambient scope | `{ gate, fromState, toState, probeOutcome? }` |
| Azure AI Content Safety circuit degraded (local deny-list fallback) | `CircuitBreakingContentSafetyGuard` | `ContentSafetyCircuitDegradedFallback` | Empty GUID tenant/workspace/project; explicit system actor | `{ kind, denialCountsByCategory }` — emitted when the content-safety breaker allows via local redaction after the remote circuit is open/unhealthy; audit failures swallowed so the LLM path is not blocked. |
| Security assessment published (trust center / procurement) | `SecurityTrustPublicationController` | `SecurityAssessmentPublished` | Tenant/Workspace/Project from ambient scope | `{ assessmentCode, summaryReference, assessorDisplayName? }` |
| Agent result JSON failed schema validation (enforced parse) | `TopologyAgentHandler`, `ComplianceAgentHandler`, `CriticAgentHandler` → `AgentResultSchemaViolationAudit` | `AuditEventTypes.AgentResultSchemaViolation` | RunId / task context when parseable | schema errors, truncated JSON, agent type |
| Coordinator run created (baseline → durable) | `BaselineMutationAuditService` (triggered by `ArchitectureRunCreateOrchestrator` baseline `Architecture.RunCreated`) | `AuditEventTypes.Run.Created` | RunId | `{ requestId, systemName }` |
| Coordinator run execution started (baseline → durable) | `BaselineMutationAuditService` (`ArchitectureRunExecuteOrchestrator` → `Architecture.RunStarted`) | `AuditEventTypes.Run.ExecuteStarted` | RunId | `{ runId }` |
| Coordinator run execution succeeded (baseline → durable) | `BaselineMutationAuditService` (`ArchitectureRunExecuteOrchestrator` → `Architecture.RunExecuteSucceeded`) | `AuditEventTypes.Run.ExecuteSucceeded` | RunId | `{ runId, resultCount }` |
| Coordinator run commit completed (baseline → durable) | Authority: `ManifestFinalizationService` co-commits Required echo during SQL finalize (**TB-956**); coordinator still via `BaselineMutationAuditService` (`Architecture.RunCompleted`) | `AuditEventTypes.Run.CommitCompleted` | RunId | Coordinator path: `{ runId, manifestVersion, systemName }`; authority path adds `warningCount`, `commitPath` |
| Coordinator run failed (baseline → durable) | `BaselineMutationAuditService` (orchestrators → `Architecture.RunFailed`) via `BaselineMutationAuditArchitectureDurableWriter` | `AuditEventTypes.Run.Failed` | RunId when parseable | `{ runId, reason }` (after baseline `Architecture.RunFailed`) |
| Coordinator run quality gate rejected (baseline → durable) | `BaselineMutationAuditService` (`ArchitectureRunExecuteOrchestrator` → `Architecture.RunQualityGateRejected`) via `BaselineMutationAuditArchitectureDurableWriter` | `AuditEventTypes.Run.QualityGateRejected` | RunId when parseable | `{ runId, traceId, agentLabel }` (after baseline `Architecture.RunQualityGateRejected`; agent-output quality gate) |
| Agent output LLM faithfulness gate warn (TB-021 Phase B) | `AgentOutputEvaluationRecorder` (post-execute trace evaluation) | `AgentOutputLlmFaithfulnessWarned` | RunId when parseable | `{ runId, traceId, agentType, llmFaithfulnessScore, minScoreWarnBelow, gateOutcome, evaluationReason }` |
| Agent output LLM faithfulness gate reject (TB-021 Phase B) | `AgentOutputEvaluationRecorder` (post-execute trace evaluation) | `AgentOutputLlmFaithfulnessRejected` | RunId when parseable | `{ runId, traceId, agentType, llmFaithfulnessScore, minScoreRejectBelow, gateOutcome, evaluationReason }` |
| Coordinator run execute retry (`LegacyRunStatus` / contract status **Failed**) | `ArchitectureRunExecuteOrchestrator` | `AuditEventTypes.Run.RetryRequested` | RunId when `runId` parses as GUID | `{ runId, previousStatus: "Failed" }` — direct `IAuditService` before baseline `Architecture.RunStarted`; clarifies durable trail when operators re-invoke execute after a failed run |
| Coordinator run selective re-execute requested (TB-938) | `RunsController` (`POST /v1/architecture/run/{runId}/execute/selective`) → `ArchitectureRunExecuteOrchestrator` (`ExecuteSelectiveRunAsync`) | `AuditEventTypes.Run.SelectiveExecuteRequested` | RunId when `runId` parses as GUID | `{ runId, includeDependents, taskIds[], agentTypes[] }` — durable trail before selective agent re-execute |
| Authority lifecycle phase transition (wave-13 suggestion 128) | `AuthorityRunLifecycleTransitionAuditor` via `BaselineMutationAuditArchitectureDurableWriter`, `AuthorityCommitFailureRecorder` | `AuditEventTypes.Run.LifecycleTransition` | RunId | `{ runId, fromPhase, toPhase, reason, correlationId? }` — append-only authority lifecycle transition on commit success/failure hooks |
| Async architecture run execute (202 + operation poll) | `RunsController` (`POST /v1/architecture/review/{runId}/execute/async`; TB-2075) | — | RunId | Returns `operationId` for `GET /v1/operations/{operationId}`; durable execute audit follows the async worker path (same class as sync `POST .../execute`) |
| Async architecture run replay (202 + operation poll) | `RunsController` (`POST /v1/architecture/review/{runId}/replay/async`; TB-2075) | — | RunId | Returns `operationId` for unified operations poll; replay audit semantics match sync replay when the operation completes |
| Agent trace blob persistence failed or timed out | `AgentExecutionTraceRecorder` | `AuditEventTypes.AgentTraceBlobPersistenceFailed` | RunId / task context when parseable | `{ traceId, runId, agentType, reason, failedBlobTypes? }` — emitted when inline blob writes after trace insert exhaust retries, time out, or throw unexpectedly; execute outcome elsewhere is unchanged. |
| Agent trace mandatory inline fallback failed or forensic verification failed | `AgentExecutionTraceRecorder` | `AuditEventTypes.AgentTraceInlineFallbackFailed` | RunId / task context when parseable | `{ traceId, runId, agentType, reason, exceptionDetail? }` — SQL inline patch threw, trace row missing on read, or blob+inline still missing non-empty prompt/response after patch; **`dbo.AgentExecutionTraces.InlineFallbackFailed`** set; execute outcome elsewhere is unchanged. |
| Orphan comparison-record remediation (execute) | `AdminDiagnosticsService` | `ComparisonRecordOrphansRemediated` | — | `{ dryRun: false, deletedCount, comparisonRecordIds[] }` — `POST .../admin/diagnostics/data-consistency/orphan-comparison-records?dryRun=false`; dry-run calls emit no audit row. |
| Orphan golden-manifest remediation (execute) | `AdminDiagnosticsService` | `GoldenManifestOrphansRemediated` | — | `{ dryRun: false, deletedCount, manifestIds[] }` — `POST .../orphan-golden-manifests?dryRun=false`; deletes `ArtifactBundles` first. |
| Orphan findings-snapshot remediation (execute) | `AdminDiagnosticsService` | `FindingsSnapshotOrphansRemediated` | — | `{ dryRun: false, deletedCount, findingsSnapshotIds[] }` — `POST .../orphan-findings-snapshots?dryRun=false`. |
| Integration outbox dead-letter retry (single) | `AdminDiagnosticsService` | `IntegrationOutboxDeadLetterRetried` | — | `{ outboxId, single: true }` — `POST .../admin/integration-outbox/dead-letters/{outboxId}/retry`. |
| Integration outbox dead-letter retry (bulk) | `AdminDiagnosticsService` | `IntegrationOutboxDeadLetterRetried` | — | `{ tenantId?, eventType?, retriedCount, outboxIds[] }` — `POST .../admin/integrations/outbox/retry-dead-letter` when `retriedCount > 0`. |
| Integration outbox dead-letter suppress | `AdminDiagnosticsService` | `IntegrationOutboxDeadLetterSuppressed` | — | `{ outboxId, comment? }` — `POST .../admin/integration-outbox/dead-letters/{outboxId}/suppress`. |
| Self-service trial bootstrap (demo seed path) | `TrialTenantBootstrapService` | `TrialProvisioned` | Tenant when parseable | trial window / demo metadata (after tenant + workspace provisioning) |
| Trial signup channel opened (`POST /v1/register`, trial local register) | `RegistrationController`, `TrialLocalIdentityAuthController` | `TrialSignupAttempted` | Empty GUID scope before tenant exists | `{ channel }` / local identity context |
| Public registration API failed (`POST /v1/register` — validation, duplicate org, or internal) | `RegistrationController` | `TrialRegistrationFailed` | Empty tenant scope (or after attempt) | `{ reason, code, message? }` — `reason` is `validation` / `conflict` / `internal` |
| Trial signup rejected (local identity, email policy, bootstrap; not `POST /v1/register` body path) | `TrialLocalIdentityAuthController`, `TrialTenantBootstrapService` | `TrialSignupFailed` | Tenant scope when known | `{ stage, reason, message? }` |
| Trial first golden manifest committed (signup → first-run funnel) | `SqlTrialFunnelCommitHook` | `TrialFirstRunCompleted` | Tenant + default workspace/project | `{ signupToCommitSeconds, trialRunUsageRatio }` |
| Trial architecture pre-seed exhausted (5 failed attempts) | `TrialArchitecturePreseedExecutor` | `TrialArchitecturePreseedFailed` | Tenant + default workspace/project | `{ attemptCount, lastError }` |
| Trial upgrade nudge shown (architect workspace) | `ClientErrorTelemetryController` (`POST /v1/diagnostics/trial-upgrade-nudge/shown`) | `TrialUpgradeNudgeShown` | Tenant + workspace/project from ambient scope | `{ trigger }` — `seats` / `expiry` / `usage` |
| Trial upgrade nudge CTA clicked | `ClientErrorTelemetryController` (`POST /v1/diagnostics/trial-upgrade-nudge/clicked`) | `TrialUpgradeNudgeClicked` | Tenant + workspace/project from ambient scope | `{ trigger }` |
| Team expansion nudge shown (paid Team architect workspace) | `ClientErrorTelemetryController` (`POST /v1/diagnostics/team-expansion-nudge/shown`) | `TeamExpansionNudgeShown` | Tenant + workspace/project from ambient scope | `{ trigger }` — `seats` / `workspaces` |
| Team expansion nudge CTA clicked | `ClientErrorTelemetryController` (`POST /v1/diagnostics/team-expansion-nudge/clicked`) | `TeamExpansionNudgeClicked` | Tenant + workspace/project from ambient scope | `{ trigger }` |
| Development catalog reset (drop/recreate local SQL catalog) | `DevelopmentCatalogResetController` (`POST /v1/diagnostics/reset-development-catalog`) | `AuditEventTypes.DevelopmentCatalogResetInvoked` | Tenant/Workspace/Project from ambient scope | `{ catalogName, demoSeedApplied, hostIsDevelopment }` — Development host + Sql storage only |
| Synthetic operator demo-pack markers (dev/demo UI validation) | `SyntheticOperatorDemoPackWriter` (`SyntheticOperatorDemoPackController`) | `SyntheticOperatorDemoPack.Marker` | Tenant/Workspace/Project from ambient scope | `POST /v1/diagnostics/synthetic-operator-demo-pack` (Development host or `Demo:Enabled`, Admin policy); filter durable audit by this event type or `DataJson.syntheticDemoPack=true`. |
| Authority committed manifest FK chain (demo trusted-baseline seed) | `DemoSeedService` | `AuthorityCommittedChainPersisted` | RunId, ManifestId | `{ source: "demo-seed", projectSlug, richFindingsAndGraph, contextSnapshotId, graphSnapshotId, findingsSnapshotId, decisionTraceId, manifestId }` — **informational** (`TryLogAsync`; LP-10) |
| Authority committed manifest FK chain (replay commit) | `ReplayRunService` | `AuthorityCommittedChainPersisted` | RunId, ManifestId | `{ source: "replay-commit", projectSlug, richFindingsAndGraph: true, … }` — emitted only after `CommitAsync` succeeds; **informational** (`TryLogAsync`; LP-10). |
| Authority committed manifest FK chain (Working career finalize/commit) | `AuthorityCommitPersistenceStage` | `AuthorityCommittedChainPersisted` | RunId, ManifestId | `{ source: "authority-career-commit", projectSlug, richFindingsAndGraph: true, … }` — **Required** fail-closed (`LogRequiredAsync` / ADR 0075; LP-10); blocks `Run.CommitCompleted` baseline echo when audit append fails. |
| Billing checkout session (Noop / Stripe / Marketplace) | `BillingCheckoutController` | `BillingCheckoutInitiated`, `BillingCheckoutCompleted` | Tenant from ambient scope | `{ provider, tier, providerSessionId? }` |
| Stripe Billing Portal session (self-serve) | `BillingCheckoutController` (`POST /v1/tenant/billing/portal`) | `BillingPortalInitiated`, `BillingPortalCompleted` | Tenant from ambient scope | `{ providerSessionId? }` — **no** portal URL or secret material |
| Customer notification channel preferences upsert | `CustomerNotificationChannelPreferencesController` (`PUT …/customer-channel-preferences`) | `TenantNotificationChannelPreferencesUpdated` | Tenant + default workspace/project from scope | `{ email, teams, outboundWebhook }` booleans |
| Tenant agent-output quality gate mode override | `SettingsController` (`PUT /v1/admin/settings/agent-output-quality-gate-mode`) | `TenantAgentOutputQualityGateModeUpdated` | Tenant + default workspace/project from scope | `{ effectiveMode }` (`WarnOnly` / `PilotStrict`) |
| Tenant agent-output quality gate mode override cleared | `SettingsController` (`DELETE /v1/admin/settings/agent-output-quality-gate-mode`) | `TenantAgentOutputQualityGateModeOverrideCleared` | Tenant + default workspace/project from scope | `{ effectiveMode }` after revert to host default |
| Tenant work-ownership delete policy updated | `SettingsController` (`PUT /v1/admin/settings/work-ownership-delete-policy`) | `TenantWorkOwnershipDeletePolicyUpdated` | Tenant + default workspace/project from scope | `{ allowCreatorDeleteOwnedWork }` — toggles whether creators may delete/archive their own unsealed work while admins retain delete rights. |
| Quality-gate definition version deprecated (wrong-definition playbook) | Operator/admin remediation (TB-974; follow-on API) | `TenantQualityGateDefinitionDeprecated` | Tenant + default workspace/project from scope | `{ deprecatedDefinitionVersion, deprecatedContentHashSha256, successorDefinitionVersion, successorContentHashSha256, reason }` |
| Append-only quality-gate superseding evaluation recorded | Operator/admin remediation (TB-974; follow-on API) | `RunQualityGateSupersedingEvaluationRecorded` | RunId + trace when present | `{ supersedingEvaluationId, misclassificationClass, originalRecordedOutcome, supersedingOutcome, originalContentHashSha256, successorContentHashSha256 }` — **no** silent UPDATE of recorded trace columns |
| Host API key rotation material issued | `AdminApiKeySettingsController` (`POST /v1/admin/settings/api-keys/rotate`) | `AdminApiKeyRotationMaterialIssued` | Tenant + default workspace/project from scope | `{ slot, deploymentAction, configPath }` — **no** key material |
| Host API key rotated by key id | `AdminApiKeySettingsController` (`POST /v1/admin/apikeys/{keyId}/rotate`) | `ApiKeyRotated` | Tenant + default workspace/project from scope | `{ keyId, slot, deploymentAction, configPath }` — **no** key material |
| Admin JWT token claims diagnostic (SSO role mapping) | `AdminAuthDiagnosticsController` (`POST /v1/admin/auth/diagnose-token`) | `AuthTokenDiagnosticRequested` | Tenant/Workspace/Project from ambient scope | `{ resolvedRoleCount, unmappedValueCount, warningCount }` — **no** bearer token material |
| Tenant architecture review board cover logo upload | `AdminController` (`POST /v1/admin/tenant/logo`) | `TenantReviewBoardCoverLogoUploaded` | Tenant + default workspace/project from scope | `{ logoByteLength }` — PNG/JPEG validated via `ArchitectureReviewBoardCoverLogoValidator`; image bytes are **not** stored in audit payload |
| Microsoft Teams incoming-webhook connection upsert | `TeamsIncomingWebhookConnectionsController` (`POST /v1/integrations/teams/connections`) | `TenantTeamsIncomingWebhookConnectionUpserted` | Tenant + default workspace/project from scope | Key Vault reference metadata (no secret material) |
| Microsoft Teams incoming-webhook connection remove | `TeamsIncomingWebhookConnectionsController` (`DELETE /v1/integrations/teams/connections`) | `TenantTeamsIncomingWebhookConnectionRemoved` | Tenant + default workspace/project from scope | connection id / scope fields |
| Tenant Azure OpenAI BYO connection upsert | `AdminAzureOpenAiConnectionController` (`POST /v1/admin/settings/azure-openai-connection`) | `TenantAzureOpenAiConnectionUpserted` | Tenant + default workspace/project from scope | endpoint host, secret name length, enabled flag — **no** API key material |
| Tenant Azure OpenAI BYO connection remove | `AdminAzureOpenAiConnectionController` (`DELETE /v1/admin/settings/azure-openai-connection`) | `TenantAzureOpenAiConnectionRemoved` | Tenant + default workspace/project from scope | connection id / scope fields — **no** secret material |
| Tenant Azure OpenAI BYO connection probe | `AdminAzureOpenAiConnectionController` (`POST /v1/admin/settings/azure-openai-connection/probe`) | — (`[MutatingAuditExcluded]` completion probe; connection row may update probe metadata only) | Tenant from ambient scope | HTTP probe outcome only — **no** API key material |
| Microsoft Teams incoming-webhook secret validation probe (no persistence) | `TeamsIncomingWebhookConnectionsController` (`POST /v1/integrations/teams/connections/validate-secret`) | — | — | Key Vault probe only — **no** durable audit row (`[MutatingAuditExcluded]` on controller) |
| Microsoft Teams incoming-webhook connection test notification (no persistence) | `TeamsIncomingWebhookConnectionsController` (`POST /v1/integrations/teams/connections/test`) | — | — | Synthetic Teams ping only — **no** durable audit row (`[MutatingAuditExcluded]` on controller) |
| Tenant ITSM connector credential reference upsert (Jira / ServiceNow) | `TenantItsmConnectorConnectionsController` (`POST /v1/integrations/itsm/connections/{provider}`) | `TenantItsmConnectorConnectionUpserted` | Tenant + default workspace/project from scope | provider label, credential secret name length, inbound webhook secret presence, enabled flag — **no** secret material |
| Tenant ITSM connector credential reference remove | `TenantItsmConnectorConnectionsController` (`DELETE /v1/integrations/itsm/connections/{provider}`) | `TenantItsmConnectorConnectionRemoved` | Tenant + default workspace/project from scope | provider label — **no** secret material |
| Jira OAuth consent flow started (Atlassian 3LO) | `TenantItsmConnectorConnectionsController` (`POST /v1/integrations/itsm/connections/jira/oauth/consent/start`) | `TenantItsmConnectorConnectionUpserted` | Tenant + default workspace/project from scope | `{ provider, authMode, oauthConsentStarted }` — **no** OAuth state, PKCE verifier, or client secret material |
| Jira OAuth consent flow completed (refresh token stored) | `TenantItsmConnectorConnectionsController` (`POST /v1/integrations/itsm/connections/jira/oauth/consent/complete`) | `TenantItsmConnectorConnectionUpserted` | Tenant + default workspace/project from scope | `{ provider, authMode, oauthConsentCompleted, credentialKeyVaultSecretNameLength, hasOAuthClientIdSecretName, hasInboundWebhookSecretName, isEnabled }` — **no** refresh token or authorization code material |
| Tenant ITSM outbound settings upsert | `TenantItsmOutboundSettingsController` (`PUT /v1/integrations/itsm/settings`) | `TenantItsmOutboundSettingsUpserted` | Tenant + default workspace/project from scope | override flags (project key, info severity send, issue-type map, ServiceNow CMDB auto-create) — **no** deployment credential material |
| Azure Boards outbound settings upsert | `AzureBoardsIntegrationsController` (`PUT /v1/integrations/azure-boards/settings`) | `TenantAzureBoardsOutboundSettingsUpserted` | Tenant + default workspace/project from scope | project name, default work item type — **no** PAT or connection secret material |
| Azure Boards connection test (no work item created) | `AzureBoardsIntegrationsController` (`POST /v1/integrations/azure-boards/test-connection`) | `IntegrationAzureBoardsConnectionTested` | Tenant + default workspace/project from scope | project / work item type probe summary — **no** secret material |
| ITSM finding ↔ ticket correlation register / update / remove | `ItsmCorrelationController` (`POST …/integrations/itsm/correlations`, `PATCH …/integrations/itsm/correlations`, `DELETE …/integrations/itsm/correlations`) | `IntegrationItsmFindingCorrelationRegistered`, `IntegrationItsmFindingCorrelationUpdated`, `IntegrationItsmFindingCorrelationRemoved` | Tenant/Workspace/Project from ambient scope | finding id, provider, prior/new external key — **no** secrets or tokens |
| ITSM outbound issue/incident create (Jira / ServiceNow) | `ItsmOutboundIssuesController` (`POST /v1/integrations/itsm/outbound/issues`) | `IntegrationJiraIssueCreateSucceeded`, `IntegrationJiraIssueCreateFailed`, `IntegrationJiraIssueCreateSkipped`, `IntegrationServiceNowIncidentCreateSucceeded`, `IntegrationServiceNowIncidentCreateFailed`, `IntegrationServiceNowIncidentCreateSkipped` | RunId / finding id when parseable | finding id, provider label, external key / skip reason — **no** secrets, tokens, or full external URLs with query strings |
| ITSM outbound issue/incident create enqueued (async durable path) | `ItsmOutboundIssuesController` (`POST /v1/integrations/itsm/outbound/issues` when `DurableAsyncCreateEnabled`) | `IntegrationItsmOutboundCreateEnqueued` | Tenant/Workspace/Project from ambient scope | `{ jobId, findingId, provider }` — **no** secrets or tokens |
| Jira inbound webhook (tenant-scoped route) | `ItsmInboundWebhooksController` (`POST /v1/integrations/webhooks/jira/tenants/{tenantId}`) | `IntegrationJiraIssueStatusSynced`, `IntegrationJiraInboundWebhookRejected`, `IntegrationItsmInboundWebhookPayloadRejected` (via `ItsmInboundWebhookSyncService`) | Tenant from route `{tenantId}` when scoped; otherwise deployment-wide secret path | external issue key / status summary — **no** shared secret or full payload |
| ServiceNow inbound webhook (tenant-scoped route) | `ItsmInboundWebhooksController` (`POST /v1/integrations/webhooks/servicenow/tenants/{tenantId}`) | `IntegrationServiceNowIncidentStatusSynced`, `IntegrationServiceNowInboundWebhookRejected`, `IntegrationItsmInboundWebhookPayloadRejected` (via `ItsmInboundWebhookSyncService`) | Tenant from route `{tenantId}` when scoped | external incident key / state summary — **no** shared secret or full payload |
| Weekly sponsor digest preferences upsert | `TenantExecDigestPreferencesController` (`POST …/tenant/exec-digest-preferences`) | `ExecDigestPreferencesUpdated` | Tenant + default workspace/project from scope | digest cadence / channel booleans (JSON) |
| Core Pilot team checklist step upsert | `CorePilotTeamChecklistController` (`PUT …/tenant/core-pilot-checklist`) | `CorePilotTeamChecklistUpdated` | Tenant + default workspace/project from scope | `{ stepIndex, isCompleted }` JSON (indexes 0–3) |
| Entra directory bound to tenant (commercial `tid` after paid conversion) | `TenantTrialController` (`POST …/tenant/link-entra`) | `TenantEntraDirectoryBound` | Tenant from ambient scope | `{ entraTenantId }` |
| Trial local identity linked to Entra `oid` (optional; same request as directory bind when `LocalEmail` + `EntraOid` set) | `TenantTrialController` (`POST …/tenant/link-entra`) | `TrialLocalIdentityLinkedToEntra` | Tenant from ambient scope | `{ normalizedEmail }` |
| Trial converted (billing integration stub) | `TenantTrialController` (`POST …/convert`) | `TenantTrialConverted` | Tenant from ambient scope | `{ targetTier }` from request body when present |
| Trial lifecycle automation (expiry → read-only → export-only → purge) | `TrialLifecycleTransitionEngine` (Worker) | `TrialLifecycleTransition` | Tenant + default workspace when known | `{ fromStatus, toStatus, reason }` JSON |
| LLM tenant daily budget warn (fire-and-forget) | `LlmDailyTenantBudgetTracker` | `AuditEventTypes.LlmTenantDailyBudgetApproaching` | Tenant/Workspace/Project from ambient scope | `{ utcDay, usedTotal, warnAt, maxTotal }` — emitted at most **once per tenant per UTC day**; scheduled on the thread pool with exception swallowing so the LLM completion path is never blocked. |
| LLM tenant monthly dollar budget warn (fire-and-forget) | `LlmMonthlyTenantDollarBudgetTracker` | `AuditEventTypes.LlmTenantMonthlyDollarBudgetApproaching` | Tenant/Workspace/Project from ambient scope | `{ utcMonth, spentUsd, warnAtUsd, includedUsd, hardCutoffUsd }` — emitted at most **once per tenant per UTC month** when estimated spend crosses `IncludedUsdPerUtcMonth * WarnFraction`; same non-blocking audit scheduling as daily budget. |
| LLM prepaid wallet auto-refill succeeded (Stripe PaymentIntent) | `LlmTenantWalletService` | `LlmWalletRefillSucceeded` | TenantId | `{ paymentIntentId, amountUsd }` — actor `system`; no card or payment-method material. |
| LLM prepaid wallet auto-refill failed | `LlmTenantWalletService` | `LlmWalletRefillFailed` | TenantId | `{ declineCode, errorMessage }` — actor `system`. |
| LLM prepaid wallet settings updated | `WalletController` (`PUT /v1/billing/wallet`) | `LlmWalletSettingsUpdated` | Tenant/Workspace/Project from ambient scope | `{ autoReplenishEnabled, monthlyCapUsd, hasPaymentMethod }` — Stripe customer/payment-method ids are **not** logged. |
| Per-run LLM budget reservation (durable spend receipt before agent batch) | `RunScopedLlmBudgetReservationService` (`ArchitectureRunExecuteOrchestrator` execute path) | `RunLlmBudgetReserved` | RunId + Tenant/Workspace/Project from ambient scope | `{ reservationId, runId, estimateUsd }` — recorded before agent batch spend. |
| LLM prompt truncated (context length guard) | `ContextLengthGuardAgentCompletionClient` | `LlmContextTruncated` | Tenant/Workspace/Project from ambient scope | `{ estimatedTokens, thresholdTokens, maxContextTokens }` — fire-and-forget when estimated prompt tokens exceed the configured threshold before completion. |
| LLM evidence summarized (context length guard) | `ContextLengthGuardAgentCompletionClient` | `LlmEvidenceSummarized` | Tenant/Workspace/Project from ambient scope | `{ estimatedTokensBefore, estimatedTokensAfter, thresholdTokens, maxContextTokens }` — fire-and-forget when `AgentExecution:EvidenceSummarization:Enabled` and estimated prompt tokens exceed threshold before hard truncation. |
| LLM completion output truncated (`finish_reason=length`) | `AuditLlmCompletionOutputTruncationReporter` | `LlmCompletionOutputTruncated` | Tenant/Workspace/Project from ambient scope | `{ deploymentName, maxOutputTokens, outputTokenCount, reasoningTokenCount }` — fire-and-forget when Azure OpenAI stops at max output tokens; structured JSON may be incomplete; run processing continues. |
| Platform identity — email OTP challenge | `EmailOtpAuthController` (`POST /v1/auth/email-otp/challenge`) | `EmailOtpCodeRequested` | Empty tenant scope before identity exists | `{ normalizedEmailHash }` — no OTP material |
| Platform identity — email OTP verify | `EmailOtpAuthController` (`POST /v1/auth/email-otp/verify`) | `EmailOtpVerificationSucceeded`, `EmailOtpVerificationFailed` | Tenant/user when resolved | challenge outcome summary — no OTP material |
| Platform identity — sign-in routing evaluate | `AuthSignInRoutingController` (`POST /v1/auth/routing/evaluate`) | `AuthSignInRoutingEvaluated` | Empty tenant scope before session | `{ normalizedEmailDomain, routingOutcome }` |
| Platform identity — sign-in method email link challenge | `AuthenticationSignInMethodsController` (`POST /v1/auth/sign-in-methods/email-otp/challenge`) | `AuthenticationIdentityLinkChallengeRequested` | Authenticated user scope | link challenge metadata — no OTP material |
| Platform identity — sign-in method email link verify | `AuthenticationSignInMethodsController` (`POST /v1/auth/sign-in-methods/email-otp/verify`) | `AuthenticationIdentityLinkConfirmed`, `AuthenticationIdentityLinkFailed` | Authenticated user scope | proposal / identity ids only |
| Platform identity — confirm sign-in method link proposal | `AuthenticationSignInMethodsController` (`POST /v1/auth/sign-in-methods/proposals/{proposalId}/confirm`) | `AuthenticationIdentityLinkConfirmed` | Authenticated user scope | `{ proposalId, identityId }` |
| Platform identity — cancel sign-in method link proposal | `AuthenticationSignInMethodsController` (`DELETE /v1/auth/sign-in-methods/proposals/{proposalId}`) | `AuthenticationIdentityLinkCancelled` | Authenticated user scope | `{ proposalId }` |
| Platform identity — remove sign-in method | `AuthenticationSignInMethodsController` (`DELETE /v1/auth/sign-in-methods/{identityId}`) | `AuthenticationIdentityRemovalRequested` | Authenticated user scope | `{ identityId }` |
| Post-auth bootstrap — create workspace | `PostAuthBootstrapController` (`POST /v1/auth/bootstrap/workspaces`) | `PostAuthWorkspaceCreated`, `PostAuthInitialOwnerAssigned` | Tenant + workspace when created | workspace id / slug summary |
| Post-auth bootstrap — select workspace | `PostAuthBootstrapController` (`POST /v1/auth/bootstrap/workspaces/select`) | `PostAuthWorkspaceCreated` | Tenant + workspace | `{ workspaceId }` |
| Post-auth bootstrap — accept invitation | `PostAuthBootstrapController` (`POST /v1/auth/bootstrap/invitations/accept`) | `AdminUserInvitationAccepted` | Tenant from invitation | `{ invitationId, tenantId }` |
| Post-auth bootstrap — access request | `PostAuthBootstrapController` (`POST /v1/auth/bootstrap/access-request`) | `PostAuthAccessRequestInitiated` | Authenticated user scope | `{ organizationName }` |
| Tenant auth domain — propose | `TenantAuthDomainAdminController` (`POST /v1/admin/identity/domains`) | `AuthDomainProposed` | Tenant from ambient scope | `{ normalizedDomain }` |
| Tenant auth domain — start verification | `TenantAuthDomainAdminController` (`POST /v1/admin/identity/domains/{normalizedDomain}/verification/start`) | `AuthDomainVerificationStarted` | Tenant from ambient scope | `{ normalizedDomain }` |
| Tenant auth domain — check verification | `TenantAuthDomainAdminController` (`POST /v1/admin/identity/domains/{normalizedDomain}/verification/check`) | `AuthDomainVerificationChecked` | Tenant from ambient scope | `{ normalizedDomain, status }` |
| Tenant auth domain — test routing | `TenantAuthDomainAdminController` (`POST /v1/admin/identity/domains/{normalizedDomain}/routing/test`) | `AuthSignInRoutingEvaluated` | Tenant from ambient scope | dry-run routing summary |
| Tenant auth domain — mark routing tested | `TenantAuthDomainAdminController` (`POST /v1/admin/identity/domains/{normalizedDomain}/routing/mark-tested`) | `AuthSignInRoutingEvaluated` | Tenant from ambient scope | `{ normalizedDomain }` |
| Tenant auth domain — set enforcement mode | `TenantAuthDomainAdminController` (`PUT /v1/admin/identity/domains/{normalizedDomain}/enforcement`) | `AuthDomainEnforcementModeChanged` | Tenant from ambient scope | `{ normalizedDomain, mode }` |
| Tenant auth domain — enable enforcement | `TenantAuthDomainAdminController` (`POST /v1/admin/identity/domains/{normalizedDomain}/enforcement/enable`) | `AuthDomainEnforcementEnabled` | Tenant from ambient scope | `{ normalizedDomain }` |
| Tenant auth domain — add recovery admin | `TenantAuthDomainAdminController` (`POST /v1/admin/identity/domains/{normalizedDomain}/recovery-admins`) | `AuthDomainRecoveryAdminAdded` | Tenant from ambient scope | recovery admin email hash only |
| Tenant auth domain — remove recovery admin | `TenantAuthDomainAdminController` (`DELETE /v1/admin/identity/domains/{normalizedDomain}/recovery-admins/{normalizedRecoveryAdminEmail}`) | `AuthDomainRecoveryAdminRemoved`, `AuthDomainLastRecoveryPathRemoved` | Tenant from ambient scope | `{ normalizedDomain }` |
| Tenant auth domain — remove domain | `TenantAuthDomainAdminController` (`DELETE /v1/admin/identity/domains/{normalizedDomain}`) | `AuthDomainRemoved` | Tenant from ambient scope | `{ normalizedDomain }` |
| Platform architecture identity conservative backfill (DA-12) | `AdminArchitectureIdentityBackfillController` (`POST /v1/admin/tenants/{tenantId}/architecture-identity/backfill`) | — (idempotent data repair; `ArchitectureIdentityBackfillReport` is the durable outcome surface) | Tenant + workspace + project from request body | linked counts — no separate audit row |
| Admin user invitation revoke | `UsersAdminController` (`DELETE /v1/admin/users/invitations/{invitationId}`) | `AdminUserInvitationRevoked` | Tenant from ambient scope | `{ invitationId }` |
| Platform tenant auth recovery grant | `PlatformIdentityRecoveryController` (`POST /v1/internal/identity/recovery/grants`) | `PlatformTenantAuthRecoveryGranted` | Target tenant | `{ grantId, normalizedDomain, expiresUtc }` |
| Platform tenant auth recovery revoke | `PlatformIdentityRecoveryController` (`DELETE /v1/internal/identity/recovery/grants/{grantId}`) | `PlatformTenantAuthRecoveryRevoked` | Target tenant when known | `{ grantId }` |
| SCIM bearer token minted (Enterprise) | `ScimTokensAdminController` (`POST /v1/admin/scim/tokens`) | `ScimTokenIssued` | Tenant from ambient scope | `{ tokenId, publicLookupKey }` — plaintext token returned once in response body only. |
| SCIM bearer token revoked | `ScimTokensAdminController` (`DELETE /v1/admin/scim/tokens/{id}`) | `ScimTokenRevoked` | Tenant from ambient scope | `{ tokenId }` |
| SCIM user provisioned | `ScimUserService` (`POST /scim/v2/Users`) | `ScimUserProvisioned` | Tenant from `IScopeContextProvider` | SCIM user id / externalId summary (JSON) |
| SCIM user updated (replace / patch) | `ScimUserService` | `ScimUserUpdated` | Tenant from scope | user id + changed fields summary |
| SCIM user deactivated | `ScimUserService` (deprovision / `Active=false`) | `ScimUserDeactivated` | Tenant from scope | user id |
| SCIM group provisioned | `ScimGroupService` | `ScimGroupProvisioned` | Tenant from scope | group id / displayName |
| SCIM group membership changed | `ScimGroupService` (`members` replace / patch) | `ScimGroupMembershipChanged` | Tenant from scope | `{ groupId }` and membership delta summary |
| SCIM resolved role overridden by group mapping | `ScimUserService` (flat PATCH `manualResolvedRole` loses to group-derived role) | `RoleOverriddenByScim` | Tenant from scope | prior vs resolved role + **`ScimResolvedRoleOrigin`** (manual vs group) |
| SAML 2.0 SP session cookie issued (ITfoxtec assertion validated; minimal payload — name id prefix + tenant claim hint) | `ArchLucidSaml2SignInAudit` (`CookieSignedInContext` / SAML2 cookie scheme) | `Saml2ServiceProviderSignInSucceeded` | Tenant from `tenant_id` claim when parseable | `{ scheme, nameIdPrefix, hasTenantIdClaim, tenantIdClaim }` — **no** raw assertion XML |
| SAML 2.0 SP sign-in failed (`/Auth/*`, ITfoxtec protocol exception on global error path) | `ArchLucidSaml2SignInAudit.TryAppendProtocolFailureAudit` | `Saml2ServiceProviderSignInFailed` | Tenant scope when resolvable (often empty on fault path) | `{ scheme, exceptionType, path }` — best-effort; never masks underlying error |
| Admin SSO wizard identity provider metadata discovery (read-only) | `IdentityProviderConfigurationController` (`POST /v1/admin/identity/discover`) | — | — | Fetches IdP metadata for wizard UI only — **no** durable audit row (`[MutatingAuditExcluded]` on controller) |
| Admin SSO wizard sandbox test login (JWT preview) | `IdentityProviderConfigurationController` (`POST /v1/admin/identity/test-login`) | — | — | Sandbox JWT preview only; **no** tenant configuration persisted (`[MutatingAuditExcluded]` on controller) |
| Admin SSO wizard activated tenant identity provider configuration | `IdentityProviderConfigurationController` (`POST /v1/admin/identity/activate`) | `IdentitySsoConfigurationActivated` | Tenant/Workspace/Project from ambient scope | `{ protocol, issuerUri, keyVaultSecretName }` — **no** certificate or client secret material |
| Admin acknowledged marketing pricing quote request (first-response SLA) | `MarketingPricingQuoteFollowUpAdminController` (`POST /v1/admin/marketing/pricing-quote-requests/{id}/acknowledge`) | `MarketingPricingQuoteRequestAcknowledged` | Tenant/Workspace/Project from ambient scope | `{ quoteRequestId, assignedOwner }` |
| Admin closed marketing pricing quote request (removed from aging triage) | `MarketingPricingQuoteFollowUpAdminController` (`POST /v1/admin/marketing/pricing-quote-requests/{id}/close`) | `MarketingPricingQuoteRequestClosed` | Tenant/Workspace/Project from ambient scope | `{ quoteRequestId }` |
| Pilot `try --real` execute started (Development; real AOAI path) | `RunsController` (`POST .../execute`) when pilot real headers present | `FirstRealValueRunStarted` | RunId | pilot / real-mode context (JSON) |
| Pilot `try --real` execute completed without fallback | `RunsController` | `FirstRealValueRunCompleted` | RunId | completion summary (JSON) |
| Pilot `try --real` seed after AOAI fallback | `ArchitectureApplicationService` (`SeedFakeResultsAsync` with `PilotSeedFakeResultsOptions.MarkRealModeFellBackToSimulator`) | `FirstRealValueRunFellBackToSimulator` | RunId | marks run row + deployment snapshot; see [`docs/library/FIRST_REAL_VALUE.md`](FIRST_REAL_VALUE.md) |
| Legacy run header promoted post-execute (`dbo.Runs.LegacyRunStatus` → `ReadyForCommit` when Topology/Cost/Compliance/Critic each yielded one result — ADR-0012) | `ArchitectureRunExecuteOrchestrator.TryPromoteRunLegacyStatusIfAllResultsPresentAsync` | `RunLegacyReadyForCommitPromoted` | RunId | `{ runId, previousLegacyRunStatus, newLegacyRunStatus }` — direct `IAuditService` (distinct from coordinator `Run.*` durable echo baseline path; applies when promotion mutates SQL) |

---

## Baseline mutation logging only (`IBaselineMutationAuditService` — not `dbo.AuditEvents`)

| Operation | Orchestrator / service | Event type constant | Notes |
|-----------|------------------------|---------------------|-------|
| Architecture run create / fail | `ArchitectureRunCreateOrchestrator` | `AuditEventTypes.Baseline.Architecture.*` | Entity id in `RecordAsync` is run id or request id; details string only. **Durable echo:** `BaselineMutationAuditService` appends `AuditEventTypes.Run.*` rows (see durable table). |
| Architecture run execute / commit | `ArchitectureRunExecuteOrchestrator`, `ArchitectureRunCommitOrchestrator`, `AuthorityDrivenArchitectureRunCommitOrchestrator` | `AuditEventTypes.Baseline.Architecture.*` (`Architecture.RunStarted`, `Architecture.RunCompleted`, `Architecture.RunFailed`, …) | Same baseline channel. **Durable echo:** `Run.*` rows from `BaselineMutationAuditService` (see durable table). |
| Governance workflow | `GovernanceWorkflowService` | `AuditEventTypes.Baseline.Governance.*` (mirrors `GovernanceAuditEventTypes`) | **Dual-write:** same service also calls `IAuditService` with top-level Core governance event types via `DurableAuditLogRetry` (see durable table above). |

**Implication:** operators searching **Audit log** in the UI see `IAuditService` rows, including governance transitions from `GovernanceWorkflowService`. Baseline mutation logs remain for grep-friendly structured logging.

---

## Known gaps (mutating behavior without durable `IAuditService` event)

**Last reviewed:** 2026-05-25.

### Mutating / lifecycle — verified

**No core gaps.** `ManifestSuperseded` durable emission shipped **2026-05-15**: after manifest finalization wires the committing run to the new golden manifest, `IGoldenManifestRepository.SupersedeUnreferencedActiveGoldenManifestsAsync` transitions **Active** rows in scope that are **not referenced** by any non-archived run (`dbo.Runs.GoldenManifestId`), and `ManifestFinalizationService` emits one **`IAuditService`** row per superseded manifest id (**repository mutation only** — audit semantics stay in the application service per matrix policy).

### System-wide historical product defects (FND-108)

The global product-defect catalog is operator-only and is not tenant-scoped. The following routes have existing `[MutatingAuditExcluded]` annotations and do not write tenant `IAuditService` events.

| Operation | Controller route | Durable system-catalog evidence |
|-----------|------------------|---------------------------------|
| Create defect draft | `POST /v1/internal/historical-product-defects` | The defect row stores the creator and creation time. |
| Bind corrected replay image | `POST /v1/internal/historical-product-defects/{defectId}/images` | The image binding is stored. The registry requires an operator identity, but the binding does not record who added it. |
| Confirm defect | `POST /v1/internal/historical-product-defects/{defectId}/confirm` | The defect row stores the confirmer and confirmation time. |

### Read-path / reserved observability (not an append-only weakness)

**None** (as of **2026-09-06**). `FindingsListAccessed` is emitted when operators call **`GET /v1/architecture/run/{runId}/findings/export/csv`** (see durable table; `DataJson` carries `format` and `findingCount`). The `POST /v1/architecture/request/{requestId}/clone` endpoint reads a request and returns a transient stripped template without persisting state. **`POST /v1/architecture/request/draft`** returns LLM-suggested wizard chips without persisting an architecture request. **`POST /v1/ask/stream`** persists conversation messages only (no `IAuditService` row on the general ask stream path). **`POST /v1/policy-packs/validate`** validates pack content JSON in-process only (no pack row, no audit row). **`POST /v1/policy-packs/{policyPackId}/simulate-bulk`** evaluates dry-run gates for up to 50 run ids without persisting pack or run state (no audit row). **`POST /v1/governance/policy-pack/draft`** returns LLM-suggested policy rules without persisting a policy pack (no audit row). **`POST /v1/admin/identity/discover`** fetches IdP metadata for the SSO wizard without persisting tenant configuration (no audit row). **`POST /v1/admin/identity/test-login`** returns a sandbox JWT preview only (no audit row).

**Open catalogued-only items: 0**

Neither weakens **DENY UPDATE/DELETE** on `dbo.AuditEvents` ([`051_AuditEvents_DenyUpdateDelete.sql`](../../ArchLucid.Persistence/Migrations/051_AuditEvents_DenyUpdateDelete.sql) / consolidated DDL).

**Layered enforcement shipped 2026-04-29**

| Layer | Mechanism |
|-------|-----------|
| Pairing (#2) | `ArchLucid.Application.Tests/Audit/BaselineMutationAuditDualWritePairingTests.cs` — every `RecordAsync(` usage in `ArchLucid.Application` must pair with durable `LogAsync`/`TryLogAsync` unless file allowlisted |
| Wiring echo CI (#3) | `scripts/ci/assert_layered_audit_wiring_echo.py` — asserts critical `AuditEventTypes.*` substrings survive refactors (`Request.*`, retry, finding-review façade, artifact synthesis, admin archival) |
| Controllers (#existing) | `scripts/ci/assert_controller_mutations_have_audit.py` unchanged |

| Surface previously flagged | Resolution | Verification |
|---------------------------|-----------|--------------|
| `FindingReviewApproved` / `FindingReviewRejected` / `FindingReviewOverridden` | `FindingReviewTrailAppendService` delegates `IFindingReviewTrailRepository.AppendAsync` and emits durable audits | Pairing passes for orchestrators touching `FindingReview`/trail only via façade when API lands |
| `ManifestArchived` cascades (`dbo.GoldenManifests.ArchivedUtc` via bulk run archival) | `AdminDiagnosticsService` logs `AuditEventTypes.ManifestArchived` after successful `ArchiveRuns*` calls (`kind`: `createdBefore:…`, `byIds`, `staleInFlight` for `POST …/diagnostics/data-consistency/stale-in-flight-runs`, or `missingArchitectureRequest` for `POST …/diagnostics/data-consistency/missing-architecture-request-runs`; TB-2190 — dry-run calls emit no audit row) | Wiring echo CI + orchestration review |
| `RequestCreated` / `RequestLocked` / `RequestReleased` | `ArchitectureRunCreateOrchestrator`, `AuthorityDrivenArchitectureRunCommitOrchestrator` + `IRunRepository.CountActiveRunsForArchitectureRequestAsync` | Wiring echo CI |
| Pipeline synthesis / findings sealing | `AuthorityPipelineStagesExecutor` | Wiring echo CI |
| Run retry durability | `ArchitectureRunExecuteOrchestrator` emits `AuditEventTypes.Run.RetryRequested` | Wiring echo CI + unit `ArchitectureRunExecuteOrchestratorRetryRequestedAuditTests` (`ArchLucid.Application.Tests`) |

**Future-drift signal.** Governance repository writes should continue to funnel through audited application services wherever possible; pairing + layering scripts are regression tripwires, not substitutes for semantic tests.

---

## Coverage statistics (manual; refresh when adding call sites)

| Metric | Approximate value |
|--------|-------------------|
| **Core `AuditEventTypes` `public const string` rows** | 476 (see CI marker above; includes nested `Baseline` and nested `Run`) |
| **`await *auditService.LogAsync` production call sites** | ~47 (excluding tests; includes bridge) |
| **`IBaselineMutationAuditService.RecordAsync` call sites** | Orchestrators + `GovernanceWorkflowService` (log-only) |
| **Known-gap catalogued-only items** | **0** — none open (see **Known gaps**) |

---

## Appendix — Core `AuditEventTypes` registry (one row per constant)

| Constant | Value | Durable audit producer(s) |
|----------|-------|---------------------------|
| `RunStarted` | `RunStarted` | `AuthorityRunOrchestrator` |
| `RunCompleted` | `RunCompleted` | `AuthorityRunOrchestrator` |
| `RunAssumptionsAcknowledged` | `RunAssumptionsAcknowledged` | `RunAssumptionAcknowledgementService` (`PUT /v1/architecture/review/{runId}/assumptions/acknowledgement`; TB-2345) |
| `RunCoverageAcknowledged` | `RunCoverageAcknowledged` | `RunCoverageAcknowledgementService` (`RunCoverageController` PUT/PATCH acknowledgement) |
| `ManifestGenerated` | `ManifestGenerated` | `AuthorityPipelineStagesExecutor` |
| `ManifestFinalized` | `ManifestFinalized` | `ManifestFinalizationService` — SQL: `sp_FinalizeManifest`; legacy sequential: same-TX when `SupportsExternalTransaction` (see `MANIFEST_FINALIZATION_TRANSACTION.md`) |
| `RunSubmitted` | `RunSubmitted` | `RunsController` (`POST /v1/architecture/run/{runId}/execute`) |
| `ManifestViewed` | `ManifestViewed` | `AuthorityQueryController` (`GET …/manifest` / `GET /v1/runs/{runId}/manifest`) |
| `ReviewTrailAccessed` | `ReviewTrailAccessed` | `AuthorityQueryController` (`GET …/pipeline-timeline`, `GET /v1/runs/{runId}/review-trail`) |
| `ProvenanceAccessed` | `ProvenanceAccessed` | `AuthorityQueryController` (`GET …/provenance`, `GET /v1/runs/{runId}/review-trail/provenance`) |
| `FindingsListAccessed` | `FindingsListAccessed` | `RunQueryController` (`GET …/architecture/run/{runId}/findings/export/csv`; `{ format, findingCount }` in `DataJson`) |
| `ReviewClarificationQuestionsAccessed` | `ReviewClarificationQuestionsAccessed` | `ReviewClarificationQuestionsController` (`GET /v1/architecture/review/{runId}/clarification-questions`) |
| `KnowledgeModelClarificationAnswersApplied` | `KnowledgeModelClarificationAnswersApplied` | `ReviewClarificationQuestionsController` (`POST /v1/architecture/review/{runId}/knowledge-model/clarification-answers`) |
| `GovernanceApprovalRequested` | `GovernanceApprovalRequested` | `GovernanceController` (`POST /v1/governance/approval-requests`) |
| `GovernanceSlackInteractivityDispatched` | `GovernanceSlackInteractivityDispatched` | `SlackInteractivityController` (`POST …/integrations/webhooks/slack/interactivity`; signature-verified dispatch) |
| `ArtifactsGenerated` | `ArtifactsGenerated` | `AuthorityPipelineStagesExecutor` |
| `ArtifactSynthesisFailed` | `ArtifactSynthesisFailed` | `AuthorityPipelineStagesExecutor` (artifact stage `catch` before rethrow) |
| `ArtifactSynthesisPartial` | `ArtifactSynthesisPartial` | `AuthorityPipelineStagesExecutor` (partial bundle branch) |
| `RequestCreated` | `Request.Created` | `ArchitectureRunCreateOrchestrator` |
| `ArchitectureRunBatchAccepted` | `Architecture.RunBatchAccepted` | `RunsController` (`POST …/architecture/request/batch`, 202; per-item persist emits `RequestCreated`) |
| `RequestLocked` | `Request.Locked` | `ArchitectureRunCreateOrchestrator` |
| `RequestReleased` | `Request.Released` | `AuthorityDrivenArchitectureRunCommitOrchestrator` |
| `ManifestSuperseded` | `ManifestSuperseded` | `ManifestFinalizationService` (post-finalize orphan Active cleanup + durable audit per superseded `ManifestId`; SQL transition via `IGoldenManifestRepository.SupersedeUnreferencedActiveGoldenManifestsAsync`) |
| `ManifestArchived` | `ManifestArchived` | `AdminDiagnosticsService` (`ArchiveRuns*` / cascade — batch `ManifestArchived`) |
| `ArchitectureReviewArchived` | `ArchitectureReviewArchived` | `ArchitectureRunArchiveService` (`POST /v1/architecture/runs/{runId}/archive`) — **Required** (`LogOrThrowAsync`); co-committed with unsealed run archive on SQL UoW (**TB-956**) |
| `FindingsSnapshotSealed` | `FindingsSnapshotSealed` | `AuthorityPipelineStagesExecutor` |
| `FindingRemediated` | `FindingRemediated` | `FindingReviewTrailAppendService` (`RecordDisposition` with `Remediated` disposition); `GovernanceStickinessController` (`POST /v1/governance/findings/{findingId}/dispositions`, `POST /v1/governance/findings/bulk-disposition`) |
| `FindingReviewApproved` | `FindingReviewApproved` | `FindingReviewTrailAppendService` |
| `FindingReviewRejected` | `FindingReviewRejected` | `FindingReviewTrailAppendService` |
| `FindingReviewOverridden` | `FindingReviewOverridden` | `FindingReviewTrailAppendService` |
| `FindingReviewDispositionRecorded` | `FindingReviewDispositionRecorded` | `GovernanceStickinessController` (`POST /v1/governance/findings/{findingId}/dispositions`); `FindingReviewTrailAppendService` (`RecordDisposition`) |
| `FindingMergeConflictResolved` | `FindingMergeConflictResolved` | `GovernanceStickinessFacade.TryResolveFindingMergeConflictAsync` (`GovernanceStickinessController` `POST /v1/governance/runs/{runId}/finding-merge-conflicts/{findingId}/resolve`) |
| `PreSealFindingConflictAccepted` | `PreSealFindingConflictAccepted` | `PreSealFindingConflictReviewService.AcceptPrimaryAsync` (`POST /v1/governance/runs/{runId}/pre-seal-finding-conflicts/{conflictId}/accept-primary`). Required audit, bound to the reviewed checkpoint and delegated actor. |
| `RiskExceptionCreated` | `RiskExceptionCreated` | `GovernanceStickinessController` (`POST /v1/governance/risk-exceptions`); `RiskExceptionService` |
| `RiskExceptionRevoked` | `RiskExceptionRevoked` | `GovernanceStickinessController` (`POST /v1/governance/risk-exceptions/{riskExceptionId}/revoke`); `RiskExceptionService` |
| `RiskExceptionRenewed` | `RiskExceptionRenewed` | `GovernanceStickinessController` (`POST /v1/governance/risk-exceptions/{riskExceptionId}/renew`); `RiskExceptionService` |
| `RiskExceptionExpired` | `RiskExceptionExpired` | `RiskExceptionService` (expires active waivers past `ExpiresAtUtc` when listed) |
| `RiskExceptionExpiryReminderSent` | `RiskExceptionExpiryReminderSent` | `WaiverExpiryNotificationService` (escalating waiver expiry email reminders at governance alert day boundaries) |
| `ArchitectureReviewRecurrenceScheduleCreated` | `ArchitectureReviewRecurrenceScheduleCreated` | `GovernanceStickinessController` (`POST /v1/governance/recurrence-schedules`) |
| `ArchitectureReviewRecurrenceScheduleUpdated` | `ArchitectureReviewRecurrenceScheduleUpdated` | `GovernanceStickinessController` (`PUT /v1/governance/recurrence-schedules/{scheduleId}`) |
| `ArchitectureReviewRecurrenceTriggered` | `ArchitectureReviewRecurrenceTriggered` | `RecurringArchitectureReviewTriggerService` |
| `ArchitectureReviewRecurrenceNotified` | `ArchitectureReviewRecurrenceNotified` | `RecurrenceCompletionNotificationService` |
| `ArchitectureReviewRecurrenceAutoDisabled` | `ArchitectureReviewRecurrenceAutoDisabled` | `RecurringArchitectureReviewTriggerService` |
| `AuthTokenDiagnosticRequested` | `Auth.TokenDiagnosticRequested` | `AdminAuthDiagnosticsController` (`POST /v1/admin/auth/diagnose-token`) |
| `FindingMuted` | `FindingMuted` | `FindingMuteController` (`POST /v1/findings/{findingId}/mute`; `DELETE /v1/findings/{findingId}/mute` — unmute is `[MutatingAuditExcluded]`) |
| `FindingFeedbackRecorded` | `FindingFeedbackRecorded` | `FindingFeedbackService.RecordAsync` — HTTP: `RunsController` / `FindingFeedbackController` feedback POST routes |
| `FindingInsightSignalRecorded` | `FindingInsightSignalRecorded` | `FindingInsightSignalController` (`POST /v1/runs/{runId}/findings/{findingId}/insight-signal`) |
| `FindingVerificationStarted` | `FindingVerificationStarted` | `FindingVerificationService.CreateReportAsync` (`POST /v1/runs/{runId}/finding-verification`) |
| `FindingVerificationCompleted` | `FindingVerificationCompleted` | `FindingVerificationService.CreateReportAsync` (`POST /v1/runs/{runId}/finding-verification`) |
| `FindingAskConversationPersisted` | `FindingAskConversationPersisted` | `IAskService.AskAboutFindingAsync` (`POST /v1/architecture/finding/{findingId}/ask`) |
| `FindingRemediationAssignmentUpdated` | `FindingRemediationAssignmentUpdated` | `FindingRemediationAssignmentController` (`PUT /v1/findings/{findingId}/remediation-assignment`) |
| `ReplayExecuted` | `ReplayExecuted` | `AuthorityReplayController` |
| `HistoricalCampaignAdmitted` | `HistoricalReplay.CampaignAdmitted` | `HistoricalCampaignCoordinator` |
| `HistoricalCampaignItemCompleted` | `HistoricalReplay.CampaignItemCompleted` | `HistoricalCampaignCoordinator` |
| `HistoricalCampaignItemEscalated` | `HistoricalReplay.CampaignItemEscalated` | `HistoricalCampaignCoordinator` |
| `HistoricalIndependentAssuranceCompleted` | `HistoricalReplay.IndependentAssuranceCompleted` | `HistoricalReplayAssurance` (**Required**, completed independently verified replay assurance) |
| `HistoricalRecordedReplayCompleted` | `HistoricalReplay.RecordedReplayCompleted` | `RecordedHistoricalReplay` (**Required**, completed recorded replay) |
| `HistoricalReplayArtifactErased` | `HistoricalReplay.ArtifactErased` | `HistoricalErasureJournal` (**Required**, records scoped replay artifact erasure) |
| `HistoricalReplayArtifactVerifiedForUse` | `HistoricalReplay.ArtifactVerifiedForUse` | `GovernedHistoricalReplayReader` (**Required**, verifies replay artifact before use) |
| `AssessmentCorrectionSupersessionRecorded` | `HistoricalReplay.AssessmentCorrectionSupersessionRecorded` | `AssessmentCorrectionSupersessionRecorder` (**Required**, append-only supersession metadata) |
| `RunPinStateChanged` | `RunPinStateChanged` | `RunsController` (`PATCH /v1/architecture/run/{runId}/pin`) |
| `OperatorSavedViewCreated` | `OperatorSavedView.Created` | `OperatorSavedViewsController` (`POST /v1/operator/saved-views`) |
| `OperatorSavedViewDeleted` | `OperatorSavedView.Deleted` | `OperatorSavedViewsController` (`DELETE /v1/operator/saved-views/{viewId}`) |
| `RunGovernanceScopeResolved` | `RunGovernanceScopeResolved` | `ExecuteTimeGovernanceScopeCaptureService` (`ArchitectureRunExecuteOrchestrator` execute path) |
| `RunOperatorGovernanceDispositionRecorded` | `RunOperatorGovernanceDispositionRecorded` | `RunOperatorGovernanceDispositionService` (`AuthorityQueryController` `POST /v1/authority/runs/{runId}/disposition`) |
| `InternalArchitectureDeterminismCheckExecuted` | `InternalArchitectureDeterminismCheckExecuted` | `InternalArchitectureDiagnosticsController` (`POST …/internal/architecture/runs/{runId}/determinism-check`) |
| `InternalArchitectureFakeResultsSeeded` | `InternalArchitectureFakeResultsSeeded` | `InternalArchitectureDiagnosticsController` (`POST …/internal/architecture/runs/{runId}/seed-fake-results`) |
| `InternalCrossTenantRollupRefreshed` | `InternalCrossTenantRollupRefreshed` | `InternalCrossTenantAnalyticsController` (`POST /v1/internal/analytics/cross-tenant/daily/refresh`) |
| `AuthorityCommittedChainPersisted` | `AuthorityCommittedChainPersisted` | `AuthorityCommitPersistenceStage` (Working career — **Required**), `DemoSeedService`, `ReplayRunService` (**informational**) |
| `ArtifactDownloaded` | `ArtifactDownloaded` | `ArtifactExportController` |
| `BundleDownloaded` | `BundleDownloaded` | `ArtifactExportController` |
| `SupportBundleDownloaded` | `SupportBundleDownloaded` | `SupportBundleController` (`POST /v1/admin/support-bundle`) |
| `SupportProblemReportSubmitted` | `SupportProblemReportSubmitted` | `SupportProblemReportsController` (`POST /v1/support/problem-reports`) |
| `SyntheticOperatorDemoPackMarker` | `SyntheticOperatorDemoPack.Marker` | `SyntheticOperatorDemoPackWriter` (`POST /v1/diagnostics/synthetic-operator-demo-pack`) |
| `SyntheticOperatorDemoPackInvoked` | `SyntheticOperatorDemoPack.Invoked` | `SyntheticOperatorDemoPackController` (`POST /v1/diagnostics/synthetic-operator-demo-pack`) |
| `RunExported` | `RunExported` | `ArtifactExportController` |
| `RunExportLineageVerified` | `RunExportLineageVerified` | `RunExportLineageVerifier` via `ArtifactExportController` (`GET …/export/verify`) |
| `ExportDownloadSucceeded` | `Export.DownloadSucceeded` | `RunsExportController` (`GET /v1/runs/{runId}/export/{format}`), `RunQueryController` (`GET …/traceability-bundle.zip`, `GET /v1/runs/{runId}/review-trail/export`), `RunComparisonController` (`GET …/run/compare/end-to-end/export/file`, `GET …/run/compare/end-to-end/export/docx`) |
| `SponsorRoiBoardPackExported` | `SponsorRoiBoardPackExported` | `RoiController` (`GET /v1/roi/sponsor-summary/board-pack`) |
| `RunExportFailed` | `Export.Failed` | `ArtifactExportController` |
| `RunExportBlobPushQueued` | `RunExportBlobPushQueued` | `ArtifactExportController` (HTTP 202 accepts enqueue; background `RunExportBlobPushService` emits succeeded/failed) |
| `RunExportBlobPushSucceeded` | `RunExportBlobPushSucceeded` | `RunExportBlobPushService` (`ArtifactExportController` queues background PUT to customer SAS) |
| `RunExportBlobPushFailed` | `RunExportBlobPushFailed` | `RunExportBlobPushService` (non-success HTTP or exception; same enqueue path as succeeded) |
| `RunExportBlobPushDeadLettered` | `RunExportBlobPushDeadLettered` | `RunExportBlobPushOutboxProcessor` (retries exhausted or destination re-validation failed at processing time) |
| `TerraformAdvisoryExportDownloaded` | `TerraformAdvisoryExportDownloaded` | `ArtifactExportController` |
| `ArchitectureAnalysisReportGenerated` | `ArchitectureAnalysisReportGenerated` | `AnalysisReportsController` |
| `ArchitectureDefinitionCsvImportDryRunExecuted` | `ArchitectureDefinitionCsvImportDryRunExecuted` | `ArchitectureDefinitionImportController` (`POST /v1/architecture/import` dry-run) |
| `ArchitectureQuickScanExecuted` | `ArchitectureQuickScanExecuted` | `ArchitectureQuickScanController` (`POST /v1/architecture/quick-scan`), `MarketingQuickScanController` (`POST /v1/marketing/quick-scan`) |
| `AuditFrameworkImported` | `AuditFramework.Imported` | `AuditFrameworkImportService` |
| `QuickScanSafetyOperationalOverrideChanged` | `QuickScanSafetyOperationalOverrideChanged` | `AdminQuickScanSafetyController` (`PUT /v1/admin/quick-scan/safety`) |
| `ArchitectureDocxExportGenerated` | `ArchitectureDocxExportGenerated` | `DocxExportController`, `RunExportAuditService`, `BackgroundJobWorkUnitExecutor` |
| `ComparisonReplayPersisted` | `ComparisonReplayPersisted` | `ComparisonAuditService` |
| `EndToEndComparisonPersisted` | `EndToEndComparisonPersisted` | `ComparisonAuditService` |
| `RequestFileImported` | `RequestFileImported` | `ImportRequestFileService` (`ImportRequestFileController`) |
| `AzureExtractorPackageUploaded` | `AzureExtractorPackage.Uploaded` | `AzureExtractorIngestService` (`AzureExtractorUploadController`) |
| `AzureExtractorPackageParseFailed` | `AzureExtractorPackage.ParseFailed` | `AzureExtractorIngestService` (`AzureExtractorUploadController`) |
| `AzureExtractorPackageSchemaRejected` | `AzureExtractorPackage.SchemaRejected` | `AzureExtractorIngestService` (`AzureExtractorUploadController`) |
| `AzureExtractorPackageIngestSucceeded` | `AzureExtractorPackage.IngestSucceeded` | `AzureExtractorIngestService` (`AzureExtractorUploadController`) |
| `AzureExtractorPackageDownloaded` | `Export.AzureExtractorPackageDownloaded` | `AzureExtractorUploadController` (`GET …/azure-extractor/packages/{packageId}`) |
| `CloudInventoryExtractorPackageUploaded` | `CloudInventoryExtractorPackage.Uploaded` | `CloudInventoryExtractorIngestService` (`CloudInventoryExtractorUploadController`) |
| `CloudInventoryExtractorPackageParseFailed` | `CloudInventoryExtractorPackage.ParseFailed` | `CloudInventoryExtractorIngestService` (`CloudInventoryExtractorUploadController`) |
| `CloudInventoryExtractorPackageSchemaRejected` | `CloudInventoryExtractorPackage.SchemaRejected` | `CloudInventoryExtractorIngestService` (`CloudInventoryExtractorUploadController`) |
| `CloudInventoryExtractorPackageIngestSucceeded` | `CloudInventoryExtractorPackage.IngestSucceeded` | `CloudInventoryExtractorIngestService` (`CloudInventoryExtractorUploadController`) |
| `CloudInventoryExtractorPackageDownloaded` | `Export.CloudInventoryExtractorPackageDownloaded` | `CloudInventoryExtractorUploadController` (`GET /v1/extractor/aws/packages/{packageId}`, `GET /v1/extractor/gcp/packages/{packageId}`) |
| `CloudInventoryExtractorPackageChunkSessionStarted` | `CloudInventoryExtractorPackage.ChunkSessionStarted` | `CloudInventoryExtractorUploadController` (`POST /v1/extractor/aws/upload-sessions`, `POST /v1/extractor/gcp/upload-sessions`) |
| `AzureExtractorPackageChunkSessionStarted` | `AzureExtractorPackage.ChunkSessionStarted` | `AzureExtractorUploadController` (`POST …/azure-extractor/upload-sessions`) |
| `AzureInventorySnapshotCreated` | `AzureInventorySnapshot.Created` | `AzureInventorySnapshotHeaderService` |
| `AzureInventorySnapshotDeleted` | `AzureInventorySnapshot.Deleted` | `InfraEvidenceSnapshotsController` (`DELETE /v1/infra-evidence/snapshots/{snapshotId}`) |
| `AzureInventorySnapshotFailed` | `AzureInventorySnapshot.Failed` | `AzureInventorySnapshotHeaderService` |
| `OperationalSecurityFindingDeduplicated` | `OperationalSecurityFinding.Deduplicated` | `OperationalSecurityFindingIngestService` — **Required**; scoped touch co-committed on SQL UoW (**TB-956**) |
| `OperationalSecurityFindingIngested` | `OperationalSecurityFinding.Ingested` | `OperationalSecurityFindingIngestService` — **Required**; ingest/revision co-committed on SQL UoW (**TB-956**) |
| `OperationalSecurityExceptionCreated` | `OperationalSecurityException.Created` | `OperationalSecurityExceptionService` |
| `OperationalSecurityExceptionExpired` | `OperationalSecurityException.Expired` | `OperationalSecurityExceptionService` (`SweepExpiredAsync`) |
| `OperationalSecurityExceptionRevoked` | `OperationalSecurityException.Revoked` | `OperationalSecurityExceptionService` |
| `RemediationInstanceClosed` | `RemediationInstance.Closed` | `RemediationInstanceService` |
| `RemediationInstanceCreated` | `RemediationInstance.Created` | `RemediationInstanceService` |
| `RemediationInstanceExecuted` | `RemediationInstance.Executed` | `RemediationInstanceService` |
| `SecurityEvidencePathVerificationRecorded` | `SecurityEvidencePath.VerificationRecorded` | `SecurityEvidencePathExplanationService` (scoped persisted path verification decision; `IAuditService.LogAsync` in explanation verification flow) |
| `ValueReportGenerated` | `ValueReportGenerated` | `ValueReportController`, `InMemoryValueReportJobQueue` |
| `ReplayExportRecorded` | `ReplayExportRecorded` | `ExportsController` |
| `ComparisonSummaryPersisted` | `ComparisonSummaryPersisted` | `ExportsController` |
| `GovernancePreCommitBlocked` | `GovernancePreCommitBlocked` | `ArchitectureRunCommitOrchestrator` (optional pre-commit gate) |
| `GovernanceBypassInvoked` | `GovernanceBypassInvoked` | `AuthorityDrivenArchitectureRunCommitOrchestrator` (pre-commit governance break-glass via commit justification) |
| `GovernancePreCommitWarned` | `GovernancePreCommitWarned` | `ArchitectureRunCommitOrchestrator` (warn-only severity in pre-commit gate) |
| `GovernancePreCommitSimulationEvaluated` | `GovernancePreCommitSimulationEvaluated` | `GovernancePreCommitSimulationController` (`POST /v1/governance/pre-finalize/simulate`) |
| `GovernanceApprovalSlaBreached` | `GovernanceApprovalSlaBreached` | `ApprovalSlaMonitor` (pending approval request past SLA deadline) |
| `RecommendationGenerated` | `RecommendationGenerated` | `AdvisoryController` |
| `RecommendationAccepted` | `RecommendationAccepted` | `AdvisoryController` |
| `RecommendationRejected` | `RecommendationRejected` | `AdvisoryController` |
| `RecommendationDeferred` | `RecommendationDeferred` | `AdvisoryController` |
| `RecommendationImplemented` | `RecommendationImplemented` | `AdvisoryController` |
| `RecommendationLearningProfileRebuilt` | `RecommendationLearningProfileRebuilt` | `RecommendationLearningController` |
| `RecommendationLearningPreviewRequested` | `RecommendationLearningPreviewRequested` | `RecommendationLearningController` |
| `RecommendationLearningProfileRolledBack` | `RecommendationLearningProfileRolledBack` | `RecommendationLearningController` |
| `ProductLearningPilotSignalRecorded` | `ProductLearningPilotSignalRecorded` | `ProductLearningController` (`POST /v1/product-learning/signals`) |
| `ProductLearningPlanningMaterialized` | `ProductLearningPlanningMaterialized` | `LearningController` (`POST /v1/learning/planning/materialize`) |
| `AdvisoryScanScheduled` | `AdvisoryScanScheduled` | `AdvisoryScanRunner`, `AdvisorySchedulingController`, `AdvisoryController` |
| `AdvisoryScanExecuted` | `AdvisoryScanExecuted` | `AdvisoryScanRunner`, `AdvisoryController` |
| `ArchitectureDigestGenerated` | `ArchitectureDigestGenerated` | `AdvisoryScanRunner`, `AdvisoryController` |
| `DecisionReceiptExported` | `DecisionReceipt.Exported` | `DraftRequestsController` (`GET /v1/architecture/draft/{draftId}/decision-receipt`); `ArtifactExportController` (`GET /v1/artifacts/runs/{runId}/decision-receipt`) |
| `DevelopmentCatalogResetInvoked` | `DevelopmentCatalogReset.Invoked` | `DevelopmentCatalogResetController` (`POST /v1/diagnostics/reset-development-catalog`) |
| `DigestSubscriptionCreated` | `DigestSubscriptionCreated` | `DigestSubscriptionsController` |
| `DigestSubscriptionToggled` | `DigestSubscriptionToggled` | `DigestSubscriptionsController` |
| `DigestDeliverySucceeded` | `DigestDeliverySucceeded` | `DigestDeliveryDispatcher` |
| `DigestDeliveryFailed` | `DigestDeliveryFailed` | `DigestDeliveryDispatcher` |
| `AlertRuleCreated` | `AlertRuleCreated` | `AlertRulesController` |
| `AlertTriggered` | `AlertTriggered` | `AlertService` |
| `AlertAcknowledged` | `AlertAcknowledged` | `AlertService` |
| `AlertResolved` | `AlertResolved` | `AlertService` |
| `AlertSuppressed` | `AlertSuppressed` | `AlertService` |
| `AlertArchived` | `AlertArchived` | `AlertsController` (`PATCH /v1/alerts/{alertId}/archive`) |
| `AlertRoutingSubscriptionCreated` | `AlertRoutingSubscriptionCreated` | `AlertRoutingSubscriptionsController` |
| `AlertRoutingSubscriptionToggled` | `AlertRoutingSubscriptionToggled` | `AlertRoutingSubscriptionsController` |
| `AlertRoutingWebhookPingExecuted` | `AlertRoutingWebhookPingExecuted` | `WebhooksController` (`POST /v1/webhooks/subscriptions/{subscriptionId}/test`); legacy `WebhookConnectionsController` (`POST /v1/integrations/webhooks/{routingSubscriptionId}/test`) |
| `AlertDeliverySucceeded` | `AlertDeliverySucceeded` | `AlertDeliveryDispatcher` |
| `AlertDeliveryFailed` | `AlertDeliveryFailed` | `AlertDeliveryDispatcher` |
| `CompositeAlertRuleCreated` | `CompositeAlertRuleCreated` | `CompositeAlertRulesController` |
| `CompositeAlertTriggered` | `CompositeAlertTriggered` | `CompositeAlertService` |
| `AlertSuppressedByPolicy` | `AlertSuppressedByPolicy` | `CompositeAlertService` |
| `AlertRuleSimulationExecuted` | `AlertRuleSimulationExecuted` | `AlertSimulationController` |
| `AlertRuleCandidateComparisonExecuted` | `AlertRuleCandidateComparisonExecuted` | `AlertSimulationController` |
| `AlertThresholdRecommendationExecuted` | `AlertThresholdRecommendationExecuted` | `AlertTuningController` |
| `OutboundWebhookDryRunProbeExecuted` | `OutboundWebhookDryRunProbeExecuted` | `OutboundWebhookDryRunController` (`POST /v1/webhooks/dry-run`) |
| `WebhookAuthorityRunCompletedSimulationExecuted` | `WebhookAuthorityRunCompletedSimulationExecuted` | `WebhookSimulationController` (`POST /v1/integrations/webhooks/simulate`) |
| `DraftIntakeAbandoned` | `DraftIntake.Abandoned` | `DraftRequestsController` (`POST /v1/architecture/draft/{draftId}/abandon`) |
| `DraftIntakeAdmissionEvaluated` | `DraftIntake.AdmissionEvaluated` | `DraftRequestsController` (`POST /v1/architecture/draft/{draftId}/admit`) |
| `DraftIntakeBranched` | `DraftIntake.Branched` | `DraftRequestsController` (`POST /v1/architecture/draft/{draftId}/branch`) |
| `DraftIntakeCreated` | `DraftIntake.Created` | `DraftRequestsController` (`POST /v1/architecture/draft`) |
| `DraftIntakePatched` | `DraftIntake.Patched` | `DraftRequestsController` (`PATCH /v1/architecture/draft/{draftId}`) |
| `DraftIntakeForceOverwriteApplied` | `DraftIntake.ForceOverwriteApplied` | `DraftForceOverwriteAuditSupport` / `DraftRequestMutateStage` (`PATCH /v1/architecture/draft/{draftId}` with `forceOverwrite: true`) — **Required** (`LogOrThrowAsync`) |
| `ArchitectureIdentityPatched` | `ArchitectureIdentity.Patched` | `ArchitecturesController` (`PATCH /v1/architectures/{architectureId}`) |
| `ArchitectureIdentityArchived` | `ArchitectureIdentity.Archived` | `ArchitecturesController` (`PATCH /v1/architectures/{architectureId}` — `archived: true`) |
| `ArchitectureIdentityRestored` | `ArchitectureIdentity.Restored` | `ArchitecturesController` (`PATCH /v1/architectures/{architectureId}` — `archived: false`) |
| `ArchitectureInventorySnapshotBound` | `ArchitectureIdentity.InventorySnapshotBound` | `ArchitecturesController` (`POST /v1/architectures/{architectureId}/inventory-binding`) — **Required** (`LogOrThrowAsync`) |
| `ArchitectureInventorySnapshotDetached` | `ArchitectureIdentity.InventorySnapshotDetached` | `ArchitecturesController` (`DELETE /v1/architectures/{architectureId}/inventory-binding`) — **Required** (`LogOrThrowAsync`) |
| `ArchitectureShareGranted` | `ArchitectureIdentity.ShareGranted` | `ArchitectureShareAuditSupport` / `ArchitecturesController` (`PUT /v1/architectures/{architectureId}/shares`) — **Required** (`LogOrThrowAsync`) |
| `ArchitectureShareRevoked` | `ArchitectureIdentity.ShareRevoked` | `ArchitectureShareAuditSupport` / `ArchitecturesController` (`DELETE /v1/architectures/{architectureId}/shares/{targetActorOid}`) — **Required** (`LogOrThrowAsync`) |
| `ArchitectureRestrictToSharesEnabled` | `ArchitectureIdentity.RestrictToSharesEnabled` | `ArchitectureShareAuditSupport` / `ArchitecturesController` (`PATCH /v1/architectures/{architectureId}/restrict-to-shares`) — **Required** (`LogOrThrowAsync`) |
| `ArchitectureRestrictToSharesDisabled` | `ArchitectureIdentity.RestrictToSharesDisabled` | `ArchitectureShareAuditSupport` / `ArchitecturesController` (`PATCH /v1/architectures/{architectureId}/restrict-to-shares`) — **Required** (`LogOrThrowAsync`) |
| `DraftIntakeQuestionAnswered` | `DraftIntake.QuestionAnswered` | `DraftRequestsController` (`POST /v1/architecture/draft/{draftId}/answer`) |
| `DraftIntakeQuestionSkipped` | `DraftIntake.QuestionSkipped` | `DraftRequestsController` (`POST /v1/architecture/draft/{draftId}/skip`) |
| `DraftIntakeReasoned` | `DraftIntake.Reasoned` | `DraftRequestsController` (`POST /v1/architecture/draft/{draftId}/reason`) |
| `DraftIntakeReopened` | `DraftIntake.Reopened` | `DraftRequestsController` (`POST /v1/architecture/draft/{draftId}/reopen`) |
| `DraftIntakeSnapshotCloned` | `DraftIntake.SnapshotCloned` | `DraftRequestsController` (`POST /v1/architecture/draft/{draftId}/clone-snapshot`) |
| `DraftIntakeSubmitted` | `DraftIntake.Submitted` | `DraftRequestsController` (`POST /v1/architecture/draft/{draftId}/submit`) |
| `ArchitectureWorkLeaseAcquired` | `DraftIntake.WorkLeaseAcquired` | `DraftRequestsController` (`POST /v1/architecture/draft/{draftId}/work-lease/acquire`) — **Required** (`LogOrThrowAsync`) |
| `ArchitectureWorkLeaseStolen` | `DraftIntake.WorkLeaseStolen` | `DraftRequestsController` (`POST /v1/architecture/draft/{draftId}/work-lease/steal`) — **Required** (`LogOrThrowAsync`) |
| `DraftIntakeTerminalPurged` | `DraftIntake.TerminalPurged` | `DraftIntakeReaperService` (background terminal draft purge) |
| `EvidenceBulkAttached` | `EvidenceBulkAttached` | `EvidenceBulkUploadController` (`POST /v1/architecture/run/{runId}/evidence/bulk`) |
| `EvidenceSourceOpened` | `EvidenceSourceOpened` | `ReviewStoredEvidenceFilesController` (`GET /v1/architecture/review/{runId}/evidence/files/{evidenceItemId}`) |
| `EvidenceProposalPromoted` | `EvidenceProposalPromoted` | `EvidenceProposalsController` (`POST /v1/admin/evidence/proposals/{resultId}/promote`) |
| `PolicyPackCreated` | `PolicyPackCreated` | `PolicyPacksAppService` |
| `PolicyPackVersionPublished` | `PolicyPackVersionPublished` | `PolicyPacksAppService` |
| `PolicyPackAssigned` | `PolicyPackAssigned` | `PolicyPacksAppService` |
| `PolicyPackAssignmentCreated` | `PolicyPackAssignmentCreated` | `PolicyPacksAppService` |
| `PolicyPackAssignmentArchived` | `PolicyPackAssignmentArchived` | `PolicyPacksAppService` |
| `PolicyPackAssignmentEnabledChanged` | `PolicyPackAssignmentEnabledChanged` | `PolicyPacksController` (`PUT /v1/policy-packs/assignments/{assignmentId}/enabled`) |
| `PolicyPackAssignmentOrganizationRequiredChanged` | `PolicyPackAssignmentOrganizationRequiredChanged` | `PolicyPacksController` (`PUT /v1/policy-packs/assignments/{assignmentId}/organization-required`) |
| `PolicyPackDuplicated` | `PolicyPackDuplicated` | `PolicyPacksAppService` (`POST /v1/policy-packs/{policyPackId}/duplicate`) |
| `PolicyPackCatalogPromoted` | `PolicyPackCatalogPromoted` | `PolicyPacksController` (`POST /v1/policy-packs/catalog/promote`) |
| `PolicyPackCatalogDemoted` | `PolicyPackCatalogDemoted` | `PolicyPacksController` (`POST /v1/policy-packs/catalog/demote`) |
| `PlatformBundledPolicyPackActivationChanged` | `PlatformBundledPolicyPackActivationChanged` | `AdminPlatformBundledPolicyPacksController` (`PUT /v1/admin/platform-bundled-policy-packs/{bundleContentFile}/activation`) |
| `PostCommitProjectionDeadLettered` | `PostCommitProjectionDeadLettered` | `PostCommitProjectionOutboxProcessor` (retries exhausted during background projection side-effects) |
| `GovernanceResolutionExecuted` | `GovernanceResolutionExecuted` | `GovernanceResolutionController` |
| `GovernanceConflictDetected` | `GovernanceConflictDetected` | `GovernanceResolutionController` |
| `GovernanceApprovalSubmitted` | `GovernanceApprovalSubmitted` | `GovernanceWorkflowService` |
| `GovernanceApprovalApproved` | `GovernanceApprovalApproved` | `GovernanceWorkflowService` |
| `PilotScorecardBaselinesUpdated` | `PilotScorecardBaselinesUpdated` | `PilotInProductScorecardService` (`PUT /v1/pilots/scorecard/baselines`) |
| `PilotCloseoutRecorded` | `PilotCloseoutRecorded` | `PilotsController` (`POST /v1/pilots/closeout`) |
| `PatternInsightsListed` | `PatternInsightsListed` | `PatternInsightsController` (`GET /v1/analytics/patterns`) |
| `SponsorProofPackGenerated` | `SponsorProofPackGenerated` | `PilotsController` (`GET /v1/pilots/runs/{runId}/sponsor-proof-pack.zip`) |
| `SponsorEvidencePackSent` | `SponsorEvidencePackSent` | `PilotsController` (`POST /v1/pilots/runs/{runId}/sponsor-pack-sent`) |
| `SponsorPreliminaryArchitectureShared` | `SponsorPreliminaryArchitectureShared` | `PilotsController` (`POST /v1/pilots/runs/{runId}/sponsor-preliminary-share`) |
| `CorePilotTeamChecklistUpdated` | `CorePilotTeamChecklistUpdated` | `CorePilotTeamChecklistController` (`PUT …/tenant/core-pilot-checklist`) |
| `GovernanceApprovalRejected` | `GovernanceApprovalRejected` | `GovernanceWorkflowService` |
| `GovernanceSelfApprovalBlocked` | `GovernanceSelfApprovalBlocked` | `GovernanceWorkflowService` |
| `GovernanceManifestPromoted` | `GovernanceManifestPromoted` | `GovernanceWorkflowService` |
| `GovernanceEnvironmentCatalogReplaced` | `GovernanceEnvironmentCatalogReplaced` | `GovernanceEnvironmentCatalogController` (`PUT /v1/governance/environment-catalog`) |
| `GovernanceEnvironmentActivated` | `GovernanceEnvironmentActivated` | `GovernanceWorkflowService` |
| `GovernanceMutationCorrectionRecorded` | `GovernanceMutationCorrectionRecorded` | `GovernanceMutationCorrectionService` (`POST /v1/governance/mutation-corrections`) |
| `GovernanceDryRunRequested` | `GovernanceDryRunRequested` | `PolicyPackDryRunService` (POST `/v1/governance/policy-packs/{id}/dry-run`; redaction-pipeline mandatory per Q37) |
| `GovernanceDryRunValidationAttempted` | `GovernanceDryRunValidationAttempted` | `GovernanceWorkflowService` (approval / promotion path with `dryRun=true`; validates write path without committing row/outbox/integration publish) |
| `DataArchivalHostLoopFailed` | `DataArchivalHostLoopFailed` | `DataArchivalHostIteration` |
| `CircuitBreakerStateTransition` | `CircuitBreakerStateTransition` | `CircuitBreakerAuditBridge` |
| `CircuitBreakerRejection` | `CircuitBreakerRejection` | `CircuitBreakerAuditBridge` |
| `CircuitBreakerProbeOutcome` | `CircuitBreakerProbeOutcome` | `CircuitBreakerAuditBridge` |
| `ContentSafetyCircuitDegradedFallback` | `ContentSafetyCircuitDegradedFallback` | `CircuitBreakingContentSafetyGuard` (degraded allow path; local deny-list after Azure Content Safety circuit unhealthy) |
| `SecurityAssessmentPublished` | `SecurityAssessmentPublished` | `SecurityTrustPublicationController` |
| `SecurityAssetAssertionCreated` | `SecurityAssetAssertion.Created` | `SecurityAssetAssertionService` (`OperationalSecurityAssetAssertionsController` `POST /v1/operational-security/asset-assertions`) — **Required**; dbo insert co-committed on SQL UoW (**TB-956**) |
| `SecurityAssetAssertionExpired` | `SecurityAssetAssertion.Expired` | `SecurityAssetAssertionService` (`OperationalSecurityAssetAssertionsController` `POST /v1/operational-security/asset-assertions/sweep-expired`) — **Required**; `ExpiryProcessedUtc` co-committed per row (**TB-956**) |
| `SecurityAssetAssertionRenewed` | `SecurityAssetAssertion.Renewed` | `SecurityAssetAssertionService` (`OperationalSecurityAssetAssertionsController` `POST /v1/operational-security/asset-assertions/{assertionId}/renew`) — **Required**; renewal co-committed on SQL UoW (**TB-956**) |
| `SecurityAssetAssertionRevoked` | `SecurityAssetAssertion.Revoked` | `SecurityAssetAssertionService` (`OperationalSecurityAssetAssertionsController` `POST /v1/operational-security/asset-assertions/{assertionId}/revoke`) — **Required**; revoke co-committed on SQL UoW (**TB-956**) |
| `SecurityDeclaredConnectionCreated` | `SecurityDeclaredConnection.Created` | `SecurityDeclaredConnectionService` (`OperationalSecurityDeclaredConnectionsController` `POST /v1/operational-security/declared-connections`) — **Required**; dbo insert co-committed on SQL UoW (**TB-956**) |
| `SecurityDeclaredConnectionExpired` | `SecurityDeclaredConnection.Expired` | `SecurityDeclaredConnectionService` (`OperationalSecurityDeclaredConnectionsController` `POST /v1/operational-security/declared-connections/sweep-expired`) — **Required**; `ExpiryProcessedUtc` co-committed per row (**TB-956**) |
| `SecurityDeclaredConnectionRenewed` | `SecurityDeclaredConnection.Renewed` | `SecurityDeclaredConnectionService` (`OperationalSecurityDeclaredConnectionsController` `POST /v1/operational-security/declared-connections/{connectionId}/renew`) — **Required**; renewal co-committed on SQL UoW (**TB-956**) |
| `SecurityDeclaredConnectionRevoked` | `SecurityDeclaredConnection.Revoked` | `SecurityDeclaredConnectionService` (`OperationalSecurityDeclaredConnectionsController` `POST /v1/operational-security/declared-connections/{connectionId}/revoke`) — **Required**; revoke co-committed on SQL UoW (**TB-956**) |
| Path explanation generate (AiInference artifact) | — | `OperationalSecurityPathsController` (`POST /v1/operational-security/paths/{pathId}/explanations`; `[MutatingAuditExcluded]`) |
| `OperatorInferredConnectionConfirmed` | `OperatorInferredConnection.Confirmed` | `OperatorInferredConnectionService` (`InfraEvidenceOperatorInferredConnectionsController` `POST /v1/infra-evidence/snapshots/{snapshotId}/operator-inferred-connections/confirm`) |
| `OperatorInferredConnectionDismissed` | `OperatorInferredConnection.Dismissed` | `OperatorInferredConnectionService` (`InfraEvidenceOperatorInferredConnectionsController` `POST /v1/infra-evidence/snapshots/{snapshotId}/operator-inferred-connections/dismiss`) |
| `AnalyticalDependencyCheckpointRecorded` | `Analysis.DependencyCheckpointRecorded` | `AnalysisDependencyAudit` (FND-083 versioned graph stages, transactionally paired with the scoped checkpoint) |
| `SecureNowArchitectNeighborhoodRecomputed` | `SecureNowArchitect.NeighborhoodRecomputed` | `SecureNowArchitectNeighborhoodRunner` (infra-evidence neighborhood diff recompute) |
| `SecureNowCollectionRunTriggered` | `SecureNowCollectionRun.Triggered` | `CollectionRunTriggerService` (`CollectionRunsController` `POST /v1/collection-runs:trigger`) |
| `SecureNowQuestionDispositionAnswered` | `SecureNowQuestionDisposition.Answered` | `SecureNowQuestionDispositionService` (`InfraEvidenceSecureNowQuestionsController` `POST /v1/infra-evidence/snapshots/{snapshotId}/questions/answer`) — **Required**; same-TX with enlisted disposition MERGE when SQL UoW can enlist (**TB-956**) |
| `SecureNowQuestionDispositionIgnored` | `SecureNowQuestionDisposition.Ignored` | `SecureNowQuestionDispositionService` (`InfraEvidenceSecureNowQuestionsController` `POST /v1/infra-evidence/snapshots/{snapshotId}/questions/ignore`) — **Required**; same-TX with enlisted disposition MERGE when SQL UoW can enlist (**TB-956**) |
| `SecureNowQuestionDispositionReopened` | `SecureNowQuestionDisposition.Reopened` | `SecureNowQuestionDispositionService` (`InfraEvidenceSecureNowQuestionsController` `POST /v1/infra-evidence/snapshots/{snapshotId}/questions/reopen`) — **Required**; same-TX with enlisted disposition MERGE when SQL UoW can enlist (**TB-956**) |
| `SecureNowPilotPathDispositionRecorded` | `SecureNowPilotPath.DispositionRecorded` | `SecureNowPilotPathDispositionService` (`PUT /v1/operational-security/paths/{pathId}/pilot-disposition`; operator Proceed / Extend / Stop choice; tenant/workspace/project-scoped `IAuditService.LogAsync`) |
| `SecureNowQuestionDispositionAnswered` | `SecureNowQuestionDisposition.Answered` | `SecureNowQuestionDispositionService` (`InfraEvidenceSecureNowQuestionsController` `POST /v1/infra-evidence/snapshots/{snapshotId}/questions/answer`; **Required**; same-TX with enlisted disposition MERGE when SQL UoW can enlist) |
| `SecureNowQuestionDispositionIgnored` | `SecureNowQuestionDisposition.Ignored` | `SecureNowQuestionDispositionService` (`InfraEvidenceSecureNowQuestionsController` `POST /v1/infra-evidence/snapshots/{snapshotId}/questions/ignore`; **Required**; same-TX when enlistment available) |
| `SecureNowQuestionDispositionReopened` | `SecureNowQuestionDisposition.Reopened` | `SecureNowQuestionDispositionService` (`InfraEvidenceSecureNowQuestionsController` `POST /v1/infra-evidence/snapshots/{snapshotId}/questions/reopen`; **Required**; same-TX when enlistment available) |
| `SecureNowInvestigationEffortInputsRecorded` | `SecureNowInvestigationEffort.InputsRecorded` | `SecureNowInvestigationEffortInputService` (`PUT /v1/operational-security/investigation-effort-inputs`; operator-entered investigation effort inputs, not customer ROI; tenant/workspace/project-scoped `IAuditService.LogAsync`) |
| `TenantProvisioned` | `TenantProvisioned` | `TenantProvisioningService` |
| `TenantSelfRegistered` | `TenantSelfRegistered` | `RegistrationController` |
| `TenantSuspended` | `TenantSuspended` | `TenantSuspendCommandService` → `IPlatformAuditRepository` (`dbo.PlatformAuditEvents`; `TenantsAdminController` `POST …/admin/tenants/{id}/suspend`) |
| `TenantUnsuspended` | `TenantUnsuspended` | `TenantSuspendCommandService` → `IPlatformAuditRepository` (`dbo.PlatformAuditEvents`; `TenantsAdminController` `POST …/admin/tenants/{id}/unsuspend`) |
| `TenantDataDeleted` | `TenantDataDeleted` | `TenantDeletionService` → `IPlatformAuditRepository` (`dbo.PlatformAuditEvents`; offboarding background job) |
| `TenantErasureOffboarded` | `TenantErasureOffboarded` | `TenantErasureCommandService` → `IPlatformAuditRepository` (`dbo.PlatformAuditEvents`; `AdminTenantsController` `POST …/admin/tenants/{id}/delete`) |
| `TenantErasureApproved` | `TenantErasureApproved` | `TenantErasureCommandService` → `IPlatformAuditRepository` (`dbo.PlatformAuditEvents`; `TenantErasureLegalHoldController` `POST …/tenant/erasure/approve`) |
| `TenantErasureQuarantineRestored` | `TenantErasureQuarantineRestored` | `TenantErasureCommandService` → `IPlatformAuditRepository` (`dbo.PlatformAuditEvents`; `AdminTenantsController` `POST …/admin/tenants/{id}/erasure/restore`) |
| `TenantErasureLegalHoldSet` | `TenantErasureLegalHoldSet` | `TenantErasureCommandService` → `IPlatformAuditRepository` (`dbo.PlatformAuditEvents`; `AdminTenantsController` `POST …/admin/tenants/{id}/erasure/legal-hold`; `TenantErasureLegalHoldController` `POST …/tenant/erasure/legal-hold`) |
| `TenantErasureLegalHoldCleared` | `TenantErasureLegalHoldCleared` | `TenantErasureCommandService` → `IPlatformAuditRepository` (`dbo.PlatformAuditEvents`; `AdminTenantsController` `DELETE …/admin/tenants/{id}/erasure/legal-hold`) |
| `ArchitectureProjectSoftDeleted` | `ArchitectureProjectSoftDeleted` | `TenantWorkspacesController` (`DELETE /v1/tenant/workspaces/{workspaceId}/projects/{projectId}`) |
| `ArchitectureProjectRestored` | `ArchitectureProjectRestored` | `TenantWorkspacesController` (`POST /v1/tenant/workspaces/{workspaceId}/projects/{projectId}/restore`) |
| `ArchitectureProjectHardPurgedRetention` | `ArchitectureProjectHardPurgedRetention` | `ArchitectureProjectRetentionPurgeBackgroundWork` (`ArchitectureProjectRetentionPurgeHostedService`; API retention purge worker) |
| `SampleRunsPurged` | `SampleRunsPurged` | `SampleRunPurgeService` → `IPlatformAuditRepository` (`dbo.PlatformAuditEvents`; `DemoController` `POST /v1/demo/purge-sample`; `AuthorityDrivenArchitectureRunCommitOrchestrator` first real commit; `SampleRunTtlHostedService` / `SampleRunTtlPurgeWorker` TTL) |
| `TrialProvisioned` | `TrialProvisioned` | `TrialTenantBootstrapService` |
| `TrialSignupAttempted` | `TrialSignupAttempted` | `RegistrationController`, `TrialLocalIdentityAuthController` |
| `TrialRegistrationFailed` | `TrialRegistrationFailed` | `RegistrationController` (failed `POST /v1/register` responses) |
| `TrialBaselineReviewCycleCaptured` | `TrialBaselineReviewCycleCaptured` | `RegistrationController` (only when prospect supplied a baseline) |
| `TrialBaselineReviewCycleUpdated` | `TrialBaselineReviewCycleUpdated` | `TenantBaselineController` (operator updated review-cycle baseline hours after an earlier capture) |
| `TrialBaselineManualPrepCaptured` | `TrialBaselineManualPrepCaptured` | `TenantBaselineController` (first save of `BaselineManualPrep*` on `dbo.Tenants`) |
| `TrialBaselineManualPrepUpdated` | `TrialBaselineManualPrepUpdated` | `TenantBaselineController` (subsequent edits after first capture) |
| `TenantCostSettingsUpdated` | `TenantCostSettingsUpdated` | `TenantCostSettingsController` (`PUT /v1/tenant/cost-settings`; per-tenant ROI cost assumptions on `dbo.TenantCostSettings`) |
| `TenantHomepageSettingsUpdated` | `TenantHomepageSettingsUpdated` | `TenantHomepageSettingsController` (`PUT /v1/tenant/homepage-settings`; workspace featured completed sample on `dbo.TenantSettings`) |
| `TenantWorkOwnershipDeletePolicyUpdated` | `Tenant.WorkOwnershipDeletePolicyUpdated` | `SettingsController` (`PUT /v1/admin/settings/work-ownership-delete-policy`; creator delete/archive policy on `dbo.TenantSettings`) |
| `TrialSignupFailed` | `TrialSignupFailed` | `TrialLocalIdentityAuthController`, `TrialTenantBootstrapService` |
| `TrialFirstRunCompleted` | `TrialFirstRunCompleted` | `SqlTrialFunnelCommitHook` |
| `TrialArchitecturePreseedFailed` | `TrialArchitecturePreseedFailed` | `TrialArchitecturePreseedExecutor` |
| `BillingCheckoutInitiated` | `BillingCheckoutInitiated` | `BillingCheckoutController` |
| `BillingCheckoutCompleted` | `BillingCheckoutCompleted` | `BillingCheckoutController` |
| `BillingPortalInitiated` | `BillingPortalInitiated` | `BillingCheckoutController` (Billing Portal session create start) |
| `BillingPortalCompleted` | `BillingPortalCompleted` | `BillingCheckoutController` (Billing Portal session created) |
| `BillingSubscriptionSuspended` | `BillingSubscriptionSuspended` | `StripeBillingSubscriptionWebhookProcessor` (dunning / payment failure) |
| `BillingSubscriptionReinstated` | `BillingSubscriptionReinstated` | `StripeBillingSubscriptionWebhookProcessor` (return to Active) |
| `BillingSubscriptionCanceled` | `BillingSubscriptionCanceled` | `StripeBillingSubscriptionWebhookProcessor` (canceled / deleted) |
| `TenantNotificationChannelPreferencesUpdated` | `TenantNotificationChannelPreferencesUpdated` | `CustomerNotificationChannelPreferencesController` |
| `TenantAgentOutputQualityGateModeUpdated` | `Tenant.AgentOutputQualityGateModeUpdated` | `SettingsController` (`PUT …/admin/settings/agent-output-quality-gate-mode`) |
| `TenantAgentOutputQualityGateModeOverrideCleared` | `Tenant.AgentOutputQualityGateModeOverrideCleared` | `SettingsController` (`DELETE …/admin/settings/agent-output-quality-gate-mode`) |
| `TenantFindingEngineControlsUpdated` | `Tenant.FindingEngineControlsUpdated` | `SettingsController` (`PUT /v1/admin/settings/finding-engine-controls`) |
| `TenantFindingEngineControlsOverridesCleared` | `Tenant.FindingEngineControlsOverridesCleared` | `SettingsController` (`DELETE /v1/admin/settings/finding-engine-controls`) |
| `TenantQualityGateDefinitionDeprecated` | `Tenant.QualityGateDefinitionDeprecated` | TB-974 wrong-definition remediation (follow-on operator API) |
| `RunQualityGateSupersedingEvaluationRecorded` | `Run.QualityGateSupersedingEvaluationRecorded` | TB-974 append-only supersession (follow-on operator API) |
| `WorkspaceModelExecutionProfileUpdated` | `Workspace.ModelExecutionProfileUpdated` | `SettingsController` (`PUT …/admin/settings/model-execution-profile`) |
| `WorkspaceModelExecutionProfileOverrideCleared` | `Workspace.ModelExecutionProfileOverrideCleared` | `SettingsController` (`DELETE …/admin/settings/model-execution-profile`) |
| `RunModelExecutionProfileOverrideApplied` | `Run.ModelExecutionProfileOverrideApplied` | `ModelExecutionProfileOverrideAuditWriter` (per-review override at run create) |
| `WorkspaceAllowedEngineSetUpdated` | `Workspace.AllowedEngineSetUpdated` | `SettingsController` (`PUT …/admin/settings/allowed-engine-set`) |
| `WorkspaceAllowedEngineSetOverrideCleared` | `Workspace.AllowedEngineSetOverrideCleared` | `SettingsController` (`DELETE …/admin/settings/allowed-engine-set`) |
| `RunModelAliasOverrideApplied` | `Run.ModelAliasOverrideApplied` | `ReviewModelAliasOverrideAuditWriter` (per-review override at run create) |
| `WorkspaceExternalSubprocessorEngineAcknowledged` | `Workspace.ExternalSubprocessorEngineAcknowledged` | `ExternalSubprocessorEngineAcknowledgmentService` (`POST …/admin/settings/external-subprocessor-engine-acknowledgment`) |
| `ModelCatalogEntryCreated` | `ModelCatalog.EntryCreated` | `AdminAgentModelCatalogController` (`PUT /v1/admin/agent-model-catalog/{aliasId}`) |
| `ModelCatalogEntryUpdated` | `ModelCatalog.EntryUpdated` | `AdminAgentModelCatalogController` (`PUT /v1/admin/agent-model-catalog/{aliasId}`) |
| `ModelCatalogEvaluationRecorded` | `ModelCatalog.EvaluationRecorded` | `AgentModelCatalogEvaluationRecorder` (`POST /v1/admin/agent-model-catalog/{aliasId}/evaluations/{taskType}/record`, `POST /v1/admin/agent-model-catalog/{aliasId}/evaluations/import-faithfulness-harness`) |
| `AgentOutputLlmFaithfulnessWarned` | `AgentOutput.LlmFaithfulnessWarned` | `AgentOutputEvaluationRecorder` (Phase B LLM faithfulness warn floor) |
| `AgentOutputLlmFaithfulnessRejected` | `AgentOutput.LlmFaithfulnessRejected` | `AgentOutputEvaluationRecorder` (Phase B LLM faithfulness reject floor) |
| `Agent.TopologyProposalConsensusEvaluated` | `Agent.TopologyProposalConsensusEvaluated` | `TopologyProposalDualModelConsensusEnricher` (dual-model topology consensus enrichment) |
| `AdminApiKeyRotationMaterialIssued` | `Admin.ApiKeyRotationMaterialIssued` | `AdminApiKeySettingsController` (`POST …/admin/settings/api-keys/rotate`) |
| `AdminDeploymentStatusViewed` | `Admin.DeploymentStatusViewed` | `AdminDeploymentStatusController` (`GET /v1/admin/deployment-status`) |
| `AdminUserInvitationAccepted` | `Admin.UserInvitationAccepted` | `PostAuthBootstrapService`, `EmailOtpAuthService`, `PostAuthBootstrapController` |
| `AdminUserInvitationCreated` | `Admin.UserInvitationCreated` | `UsersAdminController` (`POST /v1/admin/users/invite`) |
| `AdminUserInvitationRevoked` | `Admin.UserInvitationRevoked` | `UsersAdminController` |
| `AuthDomainEnforcementEnabled` | `Identity.AuthDomainEnforcementEnabled` | `TenantAuthDomainAdminController` |
| `AuthDomainEnforcementModeChanged` | `Identity.AuthDomainEnforcementModeChanged` | `TenantAuthDomainAdminController` |
| `AuthDomainLastRecoveryPathRemoved` | `Identity.AuthDomainLastRecoveryPathRemoved` | `TenantAuthDomainAdminController` |
| `AuthDomainProposed` | `Identity.AuthDomainProposed` | `TenantAuthDomainAdminController` |
| `AuthDomainRecoveryAdminAdded` | `Identity.AuthDomainRecoveryAdminAdded` | `TenantAuthDomainAdminController` |
| `AuthDomainRecoveryAdminAuthenticationVerified` | `Identity.AuthDomainRecoveryAdminAuthenticationVerified` | `EmailOtpAuthService` (recovery-admin OTP verification) |
| `AuthDomainRecoveryAdminRemoved` | `Identity.AuthDomainRecoveryAdminRemoved` | `TenantAuthDomainAdminController` |
| `AuthDomainRecoveryBypassUsed` | `Identity.AuthDomainRecoveryBypassUsed` | `EmailOtpAuthService` |
| `AuthDomainRemoved` | `Identity.AuthDomainRemoved` | `TenantAuthDomainAdminController` |
| `AuthDomainVerificationChecked` | `Identity.AuthDomainVerificationChecked` | `TenantAuthDomainAdminController` |
| `AuthDomainVerificationStarted` | `Identity.AuthDomainVerificationStarted` | `TenantAuthDomainAdminController` |
| `AuthSignInRoutingEvaluated` | `Identity.AuthSignInRoutingEvaluated` | `AuthSignInRoutingController`, `TenantAuthDomainAdminController` |
| `AuthenticationIdentityAttached` | `Identity.AuthenticationIdentityAttached` | `PlatformIdentityService` |
| `AuthenticationIdentityCreated` | `Identity.AuthenticationIdentityCreated` | `PlatformIdentityService` |
| `AuthenticationIdentityDisabled` | `Identity.AuthenticationIdentityDisabled` | `PlatformIdentityService` |
| `AuthenticationIdentityLinkCancelled` | `Identity.AuthenticationIdentityLinkCancelled` | `AuthenticationIdentityLinkingService`, `AuthenticationSignInMethodsController` |
| `AuthenticationIdentityLinkChallengeRequested` | `Identity.AuthenticationIdentityLinkChallengeRequested` | `AuthenticationIdentityLinkingService`, `AuthenticationSignInMethodsController` |
| `AuthenticationIdentityLinkConfirmed` | `Identity.AuthenticationIdentityLinkConfirmed` | `AuthenticationIdentityLinkingService`, `AuthenticationSignInMethodsController` |
| `AuthenticationIdentityLinkFailed` | `Identity.AuthenticationIdentityLinkFailed` | `AuthenticationIdentityLinkingService` |
| `AuthenticationIdentityLinkProposed` | `Identity.AuthenticationIdentityLinkProposed` | `AuthenticationIdentityLinkingService`, `AuthenticationSignInMethodsController` |
| `AuthenticationIdentityRemovalRequested` | `Identity.AuthenticationIdentityRemovalRequested` | `AuthenticationIdentityLinkingService`, `AuthenticationSignInMethodsController` |
| `EmailOtpCodeRequested` | `Identity.EmailOtpCodeRequested` | `EmailOtpAuthService`, `EmailOtpAuthController` |
| `EmailOtpCodeSent` | `Identity.EmailOtpCodeSent` | `EmailOtpAuthService` |
| `EmailOtpRateLimitTriggered` | `Identity.EmailOtpRateLimitTriggered` | `EmailOtpAuthService` |
| `EmailOtpSsoRedirectRequired` | `Identity.EmailOtpSsoRedirectRequired` | `EmailOtpAuthService` |
| `EmailOtpSuspiciousBehaviorDetected` | `Identity.EmailOtpSuspiciousBehaviorDetected` | `EmailOtpAuthService` |
| `EmailOtpVerificationFailed` | `Identity.EmailOtpVerificationFailed` | `EmailOtpAuthService` |
| `EmailOtpVerificationSucceeded` | `Identity.EmailOtpVerificationSucceeded` | `EmailOtpAuthService` |
| `PlatformTenantAuthRecoveryGranted` | `Identity.PlatformTenantAuthRecoveryGranted` | `PlatformAuthRecoveryService` |
| `PlatformTenantAuthRecoveryRevoked` | `Identity.PlatformTenantAuthRecoveryRevoked` | `PlatformAuthRecoveryService` |
| `PlatformTenantAuthRecoveryTenantNotified` | `Identity.PlatformTenantAuthRecoveryTenantNotified` | `PlatformRecoveryNotificationService` |
| `PlatformTenantAuthRecoveryUnauthorizedAttempt` | `Identity.PlatformTenantAuthRecoveryUnauthorizedAttempt` | `PlatformIdentityRecoveryController` (unauthorized grant attempt) |
| `PlatformUserCreated` | `Identity.PlatformUserCreated` | `PlatformIdentityService` |
| `PostAuthAccessRequestInitiated` | `Identity.PostAuthAccessRequestInitiated` | `PostAuthBootstrapController` |
| `PostAuthExistingOrganizationDetected` | `Identity.PostAuthExistingOrganizationDetected` | `PostAuthBootstrapService` |
| `PostAuthInitialOwnerAssigned` | `Identity.PostAuthInitialOwnerAssigned` | `PostAuthBootstrapService` |
| `PostAuthWorkspaceCreated` | `Identity.PostAuthWorkspaceCreated` | `PostAuthBootstrapService`, `PostAuthBootstrapController` |
| `PostAuthWorkspaceCreationDenied` | `Identity.PostAuthWorkspaceCreationDenied` | `PostAuthBootstrapService` |
| `UserAccountPrimaryEmailChangeRequested` | `Identity.UserAccountPrimaryEmailChangeRequested` | `UserAccountRecoveryService` |
| `UserAccountPrimaryEmailChanged` | `Identity.UserAccountPrimaryEmailChanged` | `UserAccountRecoveryService` |
| `UserInvitationValidated` | `Identity.UserInvitationValidated` | `UserInvitationPublicController` |
| `ApiKeyRotated` | `Security.ApiKeyRotated` | `AdminApiKeySettingsController` (`POST …/admin/apikeys/{keyId}/rotate`) |
| `TenantReviewBoardCoverLogoUploaded` | `Tenant.ReviewBoardCoverLogoUploaded` | `AdminController` (`POST /v1/admin/tenant/logo`) |
| `TenantTeamsIncomingWebhookConnectionUpserted` | `TenantTeamsIncomingWebhookConnectionUpserted` | `TeamsIncomingWebhookConnectionsController` |
| `TenantTeamsIncomingWebhookConnectionRemoved` | `TenantTeamsIncomingWebhookConnectionRemoved` | `TeamsIncomingWebhookConnectionsController` |
| `ExecDigestPreferencesUpdated` | `ExecDigestPreferencesUpdated` | `TenantExecDigestPreferencesController` |
| `SponsorDigestPreferencesUpdated` | `SponsorDigestPreferencesUpdated` | `TenantSponsorDigestPreferencesController` (`POST /v1/tenant/sponsor-digest-preferences`) |
| `TenantEntraDirectoryBound` | `TenantEntraDirectoryBound` | `TenantTrialController` (`POST …/tenant/link-entra`) |
| `TenantTrialConverted` | `TenantTrialConverted` | `TenantTrialController` |
| `TrialLifecycleTransition` | `TrialLifecycleTransition` | `TrialLifecycleTransitionEngine` |
| `TrialLimitExceeded` | `TrialLimitExceeded` | `TrialLimitExceededAuditFilter`, `TrialLimitProblemResponse.TryLogAuditAsync` (on `TrialLimitExceededException`) |
| `TrialLocalIdentityLinkedToEntra` | `TrialLocalIdentityLinkedToEntra` | `TenantTrialController` (`POST …/tenant/link-entra`; when local link succeeds) |
| `ComparisonRecordOrphansRemediated` | `ComparisonRecordOrphansRemediated` | `AdminDiagnosticsService` (orphan comparison-record remediation execute) |
| `GoldenManifestOrphansRemediated` | `GoldenManifestOrphansRemediated` | `AdminDiagnosticsService` (orphan golden-manifest remediation execute) |
| `GraphMergeInvariantViolation` | `GraphMerge.InvariantViolation` | `GraphMergeRuntimeInvariantReporter` (post-merge graph invariant violations; non-blocking) |
| `FindingsSnapshotOrphansRemediated` | `FindingsSnapshotOrphansRemediated` | `AdminDiagnosticsService` (orphan findings-snapshot remediation execute) |
| `AgentResultSchemaViolation` | `AgentResultSchemaViolation` | `AgentResultSchemaViolationAudit` (topology / compliance / critic handlers on `AgentResultSchemaViolationException`) |
| `AgentTraceBlobPersistenceFailed` | `AgentTraceBlobPersistenceFailed` | `AgentExecutionTraceRecorder` |
| `AgentTraceInlineFallbackFailed` | `AgentTraceInlineFallbackFailed` | `AgentExecutionTraceRecorder` |
| `LlmContextTruncated` | `LlmContextTruncated` | `ContextLengthGuardAgentCompletionClient` (fire-and-forget; prompt truncated when estimated tokens exceed threshold) |
| `LlmEvidenceSummarized` | `LlmEvidenceSummarized` | `ContextLengthGuardAgentCompletionClient` (fire-and-forget; evidence summarized when estimated tokens exceed threshold and summarization is enabled) |
| `LlmCompletionOutputTruncated` | `LlmCompletionOutputTruncated` | `AuditLlmCompletionOutputTruncationReporter` (fire-and-forget; Azure OpenAI `finish_reason=length`) |
| `TrialUpgradeNudgeShown` | `TrialUpgradeNudgeShown` | `ClientErrorTelemetryController` (`POST /v1/diagnostics/trial-upgrade-nudge/shown`) |
| `TrialUpgradeNudgeClicked` | `TrialUpgradeNudgeClicked` | `ClientErrorTelemetryController` (`POST /v1/diagnostics/trial-upgrade-nudge/clicked`) |
| `TeamExpansionNudgeShown` | `TeamExpansionNudgeShown` | `ClientErrorTelemetryController` (`POST /v1/diagnostics/team-expansion-nudge/shown`) |
| `TeamExpansionNudgeClicked` | `TeamExpansionNudgeClicked` | `ClientErrorTelemetryController` (`POST /v1/diagnostics/team-expansion-nudge/clicked`) |
| `TechnologyLedgerEntryUpdated` | `TechnologyLedgerEntryUpdated` | `TechnologyLedgerController` (`PATCH /v1/runs/{runId}/technology-ledger/{entryId}`) |
| `LlmTenantDailyBudgetApproaching` | `LlmTenantDailyBudgetApproaching` | `LlmDailyTenantBudgetTracker` (fire-and-forget; one row per tenant per UTC day) |
| `LlmTenantMonthlyDollarBudgetApproaching` | `LlmTenantMonthlyDollarBudgetApproaching` | `LlmMonthlyTenantDollarBudgetTracker` (fire-and-forget; one row per tenant per UTC month) |
| `LlmWalletRefillSucceeded` | `LlmWalletRefillSucceeded` | `LlmTenantWalletService` (Stripe auto-refill; actor `system`) |
| `LlmWalletRefillFailed` | `LlmWalletRefillFailed` | `LlmTenantWalletService` (Stripe auto-refill failure; actor `system`) |
| `LlmWalletSettingsUpdated` | `LlmWalletSettingsUpdated` | `WalletController` (`PUT /v1/billing/wallet`) |
| `LlmCostTuningUpdated` | `LlmCostTuningUpdated` | `AdminLlmCostTuningController` (persisted USD-per-token rates for cost estimation) |
| `RunLlmBudgetReserved` | `Run.LlmBudgetReserved` | `RunScopedLlmBudgetReservationService` (per-run LLM budget reservation before agent batch execution) |
| `ScimTokenIssued` | `ScimTokenIssued` | `ScimTokensAdminController` |
| `ScimTokenRevoked` | `ScimTokenRevoked` | `ScimTokensAdminController` |
| `ScimUserProvisioned` | `ScimUserProvisioned` | `ScimUserService` |
| `ScimUserUpdated` | `ScimUserUpdated` | `ScimUserService` |
| `ScimUserDeactivated` | `ScimUserDeactivated` | `ScimUserService` |
| `ScimGroupProvisioned` | `ScimGroupProvisioned` | `ScimGroupService` |
| `ScimGroupMembershipChanged` | `ScimGroupMembershipChanged` | `ScimGroupService` |
| `RoleOverriddenByScim` | `RoleOverriddenByScim` | `ScimUserService` (group-derived role replaces manual PATCH resolution; provenance payload) |
| `Saml2ServiceProviderSignInSucceeded` | `Saml2ServiceProviderSignInSucceeded` | `ArchLucidSaml2SignInAudit` (SAML2 `CookieSignedInContext`; minimal name-id / tenant payload) |
| `Saml2ServiceProviderSignInFailed` | `Saml2ServiceProviderSignInFailed` | `ArchLucidSaml2SignInAudit.TryAppendProtocolFailureAudit` (`/Auth/*` ITfoxtec protocol faults; best-effort) |
| `IdentitySsoConfigurationActivated` | `Identity.SsoConfigurationActivated` | `IdentityProviderConfigurationController` (`POST /v1/admin/identity/activate`) |
| `IntegrationHostedAzureExtractorConfigured` | `Integration.HostedAzureExtractorConfigured` | `HostedAzureExtractorAdminController` (`POST /v1/admin/azure-extractor/hosted/configure`) |
| `CloudConnectionAwsConnected` | `CloudConnection.AwsConnected` | `AwsTier2ConnectionController` (`POST /v1/aws-extractor/connections`) |
| `CloudConnectionAwsPolled` | `CloudConnection.AwsPolled` | `HostedAwsExtractorRunService` (scheduled auto-pull and on-demand hosted run) |
| `CloudConnectionAwsDisconnected` | `CloudConnection.AwsDisconnected` | `AwsTier2ConnectionController` (`DELETE /v1/aws-extractor/connections/{connectionId}`) |
| `CloudConnectionGcpConnected` | `CloudConnection.GcpConnected` | `GcpTier2ConnectionController` (`POST /v1/gcp-extractor/connections`) |
| `CloudConnectionGcpPolled` | `CloudConnection.GcpPolled` | `HostedGcpExtractorRunService` (scheduled auto-pull and on-demand hosted run) |
| `CloudConnectionGcpDisconnected` | `CloudConnection.GcpDisconnected` | `GcpTier2ConnectionController` (`DELETE /v1/gcp-extractor/connections/{connectionId}`) |
| `MarketingPricingQuoteRequestAcknowledged` | `Marketing.PricingQuoteRequestAcknowledged` | `MarketingPricingQuoteFollowUpAdminController` (`POST /v1/admin/marketing/pricing-quote-requests/{id}/acknowledge`) |
| `MarketingPricingQuoteRequestClosed` | `Marketing.PricingQuoteRequestClosed` | `MarketingPricingQuoteFollowUpAdminController` (`POST /v1/admin/marketing/pricing-quote-requests/{id}/close`) |
| `IdentityCustomRoleCreated` | `Identity.CustomRoleCreated` | `CustomRolesAdminController` (`POST /v1/admin/roles`) |
| `IdentityCustomRoleUpdated` | `Identity.CustomRoleUpdated` | `CustomRolesAdminController` (`PUT /v1/admin/roles/{roleId}`) |
| `IdentityCustomRoleAssigned` | `Identity.CustomRoleAssigned` | `CustomRoleService.AssignAsync` (`POST /v1/admin/roles/{roleId}/assign`; Required audit co-commits with assignment) |
| `FirstRealValueRunStarted` | `FirstRealValueRunStarted` | `RunsController` (pilot real execute) |
| `FirstRealValueRunCompleted` | `FirstRealValueRunCompleted` | `RunsController` (pilot real execute success) |
| `FirstRealValueRunFellBackToSimulator` | `FirstRealValueRunFellBackToSimulator` | `ArchitectureApplicationService` (pilot seed after real-mode fallback) |
| `RunLegacyReadyForCommitPromoted` | `RunLegacyReadyForCommitPromoted` | `ArchitectureRunExecuteOrchestrator` (post-execute LegacyRunStatus promotion — ADR-0012) |
| `IntegrationJiraIssueStatusSynced` | `Integration.JiraIssueStatusSynced` | `ItsmInboundWebhookSyncService` (Jira inbound webhook) |
| `IntegrationServiceNowIncidentStatusSynced` | `Integration.ServiceNowIncidentStatusSynced` | `ItsmInboundWebhookSyncService` (ServiceNow inbound webhook) |
| `IntegrationJiraInboundWebhookRejected` | `Integration.JiraInboundWebhookRejected` | `ItsmInboundWebhookSyncService` (Jira inbound validation / rejection) |
| `IntegrationServiceNowInboundWebhookRejected` | `Integration.ServiceNowInboundWebhookRejected` | `ItsmInboundWebhookSyncService` (ServiceNow inbound validation / rejection) |
| `IntegrationItsmInboundWebhookPayloadRejected` | `Integration.ItsmInboundWebhookPayloadRejected` | `ItsmInboundWebhookSyncService` / `ItsmInboundWebhooksController` (oversized webhook body) |
| `IntegrationItsmInboundWebhookReplayIgnored` | `Integration.ItsmInboundWebhookReplayIgnored` | `ItsmInboundWebhookSyncService` (duplicate delivery/event id within retention; no status mutation; TB-968) |
| `TenantItsmConnectorConnectionUpserted` | `TenantItsmConnectorConnectionUpserted` | `TenantItsmConnectorConnectionsController` (`POST /v1/integrations/itsm/connections/{provider}`; `POST /v1/integrations/itsm/connections/jira/oauth/consent/start`; `POST /v1/integrations/itsm/connections/jira/oauth/consent/complete`) |
| `TenantItsmConnectorConnectionRemoved` | `TenantItsmConnectorConnectionRemoved` | `TenantItsmConnectorConnectionsController` (`DELETE /v1/integrations/itsm/connections/{provider}`) |
| `TenantItsmOutboundSettingsUpserted` | `TenantItsmOutboundSettingsUpserted` | `TenantItsmOutboundSettingsController` (`PUT /v1/integrations/itsm/settings`) |
| `TenantAzureBoardsOutboundSettingsUpserted` | `TenantAzureBoardsOutboundSettingsUpserted` | `AzureBoardsIntegrationsController` (outbound settings upsert) |
| `TenantAzureOpenAiConnectionUpserted` | `TenantAzureOpenAiConnectionUpserted` | `AdminAzureOpenAiConnectionController` (`POST /v1/admin/settings/azure-openai-connection`) |
| `TenantAzureOpenAiConnectionRemoved` | `TenantAzureOpenAiConnectionRemoved` | `AdminAzureOpenAiConnectionController` (`DELETE /v1/admin/settings/azure-openai-connection`) |
| `IntegrationAzureBoardsConnectionTested` | `Integration.AzureBoardsConnectionTested` | `AzureBoardsIntegrationsController` (connection test; no work item created) |
| `IntegrationAzureBoardsWorkItemCreateSucceeded` | `Integration.AzureBoardsWorkItemCreateSucceeded` | `AzureBoardsExternalTicketConnector` / ITSM outbound create path |
| `IntegrationAzureBoardsWorkItemCreateFailed` | `Integration.AzureBoardsWorkItemCreateFailed` | same |
| `IntegrationAzureBoardsWorkItemCreateSkipped` | `Integration.AzureBoardsWorkItemCreateSkipped` | same |
| `IntegrationItsmFindingCorrelationRegistered` | `Integration.ItsmFindingCorrelationRegistered` | `ItsmCorrelationController` (`POST …/integrations/itsm/correlations`) |
| `IntegrationItsmFindingCorrelationUpdated` | `Integration.ItsmFindingCorrelationUpdated` | `ItsmCorrelationController` (`PATCH …/integrations/itsm/correlations`) |
| `IntegrationItsmFindingCorrelationRemoved` | `Integration.ItsmFindingCorrelationRemoved` | `ItsmCorrelationController` (`DELETE …/integrations/itsm/correlations`) |
| `IntegrationItsmOutboundCreateEnqueued` | `Integration.ItsmOutboundCreateEnqueued` | `ItsmOutboundIssuesController` (`POST …/integrations/itsm/outbound/issues` when durable async create enabled) |
| `IntegrationJiraIssueCreateSucceeded` | `Integration.JiraIssueCreateSucceeded` | `ItsmOutboundIssuesController` (`POST …/integrations/itsm/outbound/issues`); `ItsmOutboundIssueCreationService` |
| `IntegrationJiraIssueCreateFailed` | `Integration.JiraIssueCreateFailed` | same |
| `IntegrationJiraIssueCreateSkipped` | `Integration.JiraIssueCreateSkipped` | same |
| `IntegrationServiceNowIncidentCreateSucceeded` | `Integration.ServiceNowIncidentCreateSucceeded` | same |
| `IntegrationServiceNowIncidentCreateFailed` | `Integration.ServiceNowIncidentCreateFailed` | same |
| `IntegrationServiceNowIncidentCreateSkipped` | `Integration.ServiceNowIncidentCreateSkipped` | same |
| `IntegrationOutboxDeadLetterRetried` | `Integration.OutboxDeadLetterRetried` | `AdminDiagnosticsService` (single `POST …/admin/integration-outbox/dead-letters/{outboxId}/retry`; bulk `POST …/admin/integrations/outbox/retry-dead-letter` when `retriedCount > 0`) |
| `IntegrationOutboxDeadLetterSuppressed` | `Integration.OutboxDeadLetterSuppressed` | `AdminDiagnosticsService` (`POST …/admin/integration-outbox/dead-letters/{outboxId}/suppress`) |
| `IntegrationConfluenceFirstValueReportPublished` | `Integration.ConfluenceFirstValueReportPublished` | `ConfluencePublishingAdminController` (`POST …/admin/integrations/confluence/first-value-report`) |
| `ArchitectureIntelligenceRunCompleted` | `ArchitectureIntelligence.RunCompleted` | `ArchitectureIntelligenceController` (architecture intelligence run / golden paths) |
| `ArchitectureIntelligenceGoldenTestCompleted` | `ArchitectureIntelligence.GoldenTestCompleted` | `ArchitectureIntelligenceController` (golden test completion) |
| `TenantBrandingProfileChanged` | `TenantBrandingProfile.Changed` | `TenantBrandingAdminController` (`PUT /v1/infra-evidence/branding/admin/draft`); `SqlTenantBrandingProfileRepository` (tenant branding profile upsert) |
| `TenantBrandingProfileActivated` | `TenantBrandingProfile.Activated` | `TenantBrandingAdminController` (`POST /v1/infra-evidence/branding/admin/activate`) |
| `TenantBrandingProfileReverted` | `TenantBrandingProfile.Reverted` | `TenantBrandingAdminController` (`POST /v1/infra-evidence/branding/admin/revert`) |
| `TenantBrandAssetUploaded` | `TenantBrandAsset.Uploaded` | `BrandAssetController` (`POST /v1/infra-evidence/branding/assets`); `POST /v1/infra-evidence/branding/assets` |
| `TenantCatalogMigrationStarted` | `TenantCatalogMigrationStarted` | `TenantCatalogMigrationOrchestrator` (`POST /v1/admin/tenants/{tenantId}/catalog-migration/start`) |
| `TenantCatalogMigrationProjectionRefreshCompleted` | `TenantCatalogMigrationProjectionRefreshCompleted` | `TenantCatalogMigrationOrchestrator` (`POST /v1/admin/tenants/{tenantId}/catalog-migration/projection-refresh`) |
| `TenantCatalogMigrationVerificationPassed` | `TenantCatalogMigrationVerificationPassed` | `TenantCatalogMigrationOrchestrator` (`POST /v1/admin/tenants/{tenantId}/catalog-migration/verify` when probe passes) |
| `TenantCatalogMigrationVerificationFailed` | `TenantCatalogMigrationVerificationFailed` | `TenantCatalogMigrationOrchestrator` (`POST /v1/admin/tenants/{tenantId}/catalog-migration/verify` when probe fails) |
| `TenantCatalogMigrationCompleted` | `TenantCatalogMigrationCompleted` | `TenantCatalogMigrationOrchestrator` (`POST /v1/admin/tenants/{tenantId}/catalog-migration/complete`) |
| `TenantCatalogMigrationCatalogAttachAcknowledged` | `TenantCatalogMigrationCatalogAttachAcknowledged` | `TenantCatalogMigrationOrchestrator` (`POST /v1/admin/tenants/{tenantId}/catalog-migration/acknowledge-catalog-attach`; TB-2069) |
| `PilotScorecardValueMetricsSubmitted` | `PilotScorecardValueMetricsSubmitted` | `PilotsController` |
| `AlertMaintenanceShadowCompleted` | `AlertMaintenanceShadowCompleted` | `GovernedMaintenanceShadowJournal` (shadow evaluation completed) |
| `AlertMaintenanceShadowDecision` | `AlertMaintenanceShadowDecision` | `GovernedMaintenanceShadowJournal` (shadow handling decision) |
| `AlertMaintenanceShadowScheduled` | `AlertMaintenanceShadowScheduled` | `GovernedMaintenanceShadowJournal` (shadow evaluation scheduled) |
| `ApprovedArchitectureRegistryEntryCreated` | `ApprovedArchitectureRegistryEntryCreated` | `ApprovedArchitectureRegistryController` (`POST /v1/approved-architecture-registry`) |
| `ApprovedArchitectureRegistryEntryRetired` | `ApprovedArchitectureRegistryEntryRetired` | `ApprovedArchitectureRegistryController` (`POST /v1/approved-architecture-registry/{entryId}/retire`) |
| `GovernanceApprovalChangesRequested` | `GovernanceApprovalChangesRequested` | `GovernanceWorkflowReviewStage`, `SlackInteractivityController`, `TeamsInteractivityController` |
| `GovernanceTeamsInteractivityDispatched` | `GovernanceTeamsInteractivityDispatched` | `TeamsInteractivityController` (`POST /v1/integrations/webhooks/teams/interactivity`) |
| `OperationalSafetyPolicyUpdated` | `OperationalSafetyPolicyUpdated` | `OperationalSafetyPolicySettings` (`PUT /v1/admin/settings/operational-safety`) |
| `RemediationOperationalPlanReviewDecision` | `RemediationInstance.OperationalPlanReviewDecision` | `RemediationInstanceService` (operational plan review; **binding-requested** co-commits with scoped binding update on SQL UoW; **approval-commit-requested** co-commits with scoped approval; deny-only paths sequential) |

When adding a Core constant, add a row here and bump `audit-core-const-count`.

**OpenAPI review-noun aliases (canonical HTTP surface):** mutating paths under `/v1/architecture/review/…`, `/v1/artifacts/reviews/…`, and `/v1/authority/reviews/…` are the buyer-facing spellings of the same audited operations documented above for `/v1/architecture/run/…`, `/v1/artifacts/runs/…`, and `/v1/authority/runs/…`. Explicit route mentions for CI:

- `POST /v1/architecture/review/compare/end-to-end/summary`
- `POST /v1/architecture/review/exports/compare/summary`
- `POST /v1/architecture/review/exports/{exportRecordId}/replay`
- `POST /v1/architecture/review/exports/{exportRecordId}/replay/metadata`
- `POST /v1/architecture/evidence/extract-text`
- `POST /v1/architecture/review/{runId}/evidence/bulk`
- `POST /v1/architecture/review/{runId}/execute/selective`
- `POST /v1/architecture/review/{runId}/finalize`
- `POST /v1/architecture/review/{runId}/replay`
- `POST /v1/architecture/review/{runId}/result`
- `POST /v1/artifacts/reviews/{runId}/export/push`
- `POST /v1/artifacts/reviews/{runId}/terraform-pr`
- `POST /v1/authority/reviews/{runId}/disposition`

---

## Appendix — `AuditEventTypes.Run` registry (canonical coordinator durable rows)

| Constant | Value | Durable audit producer(s) |
|----------|-------|---------------------------|
| `Run.Created` | `Run.Created` | `BaselineMutationAuditService` / `BaselineMutationAuditArchitectureDurableWriter` (baseline `Architecture.RunCreated`) |
| `Run.ExecuteStarted` | `Run.ExecuteStarted` | `BaselineMutationAuditService` / `BaselineMutationAuditArchitectureDurableWriter` (baseline `Architecture.RunStarted`) |
| `Run.ExecuteSucceeded` | `Run.ExecuteSucceeded` | `BaselineMutationAuditService` / `BaselineMutationAuditArchitectureDurableWriter` (baseline `Architecture.RunExecuteSucceeded`) |
| `Run.CommitCompleted` | `Run.CommitCompleted` | `BaselineMutationAuditService` / `BaselineMutationAuditArchitectureDurableWriter` (baseline `Architecture.RunCompleted`) |
| `Run.Failed` | `Run.Failed` | `BaselineMutationAuditService` / `BaselineMutationAuditArchitectureDurableWriter` (baseline `Architecture.RunFailed`) |
| `Run.QualityGateRejected` | `Run.QualityGateRejected` | `BaselineMutationAuditService` / `BaselineMutationAuditArchitectureDurableWriter` (baseline `Architecture.RunQualityGateRejected`) |
| `Run.RetryRequested` | `Run.RetryRequested` | `ArchitectureRunExecuteOrchestrator` (`ExecuteRunAsync` when load maps to `ArchitectureRunStatus.Failed`; scoped tenant/workspace/project + `RunId`) |
| `Run.SelectiveExecuteRequested` | `Run.SelectiveExecuteRequested` | `RunsController` (`POST /v1/architecture/run/{runId}/execute/selective`) → `ArchitectureRunExecuteOrchestrator` (`ExecuteSelectiveRunAsync`; scoped tenant/workspace/project + `RunId`; payload `includeDependents`, `taskIds`, `agentTypes`) |
| `Run.IncrementalReReviewCompleted` | `Run.IncrementalReReviewCompleted` | `SelectiveExecuteIncrementalReReviewCoordinator`, `ClarificationAnswerReReviewCoordinator` (incremental re-review after selective execute or clarification apply) |
| `Run.LifecycleTransition` | `Run.LifecycleTransition` | `AuthorityRunLifecycleTransitionAuditor` via `BaselineMutationAuditArchitectureDurableWriter`, `AuthorityCommitFailureRecorder` (authority lifecycle phase transition on commit hooks) |
| `Operation.CancelRequested` | `Operation.CancelRequested` | `OperationsController` (`POST /v1/operations/{operationId}/cancel`; TB-2076 cooperative cancel) |

When adding a `Run` constant, add a row here and bump `audit-core-const-count`.

---

## Appendix — `AuditEventTypes.Baseline` registry (structured baseline log only)

| Constant path | Value | Baseline producer(s) |
|---------------|-------|----------------------|
| `Baseline.Architecture.RunCreated` | `Architecture.RunCreated` | `ArchitectureRunCreateOrchestrator` |
| `Baseline.Architecture.RunStarted` | `Architecture.RunStarted` | `ArchitectureRunExecuteOrchestrator` |
| `Baseline.Architecture.RunExecuteSucceeded` | `Architecture.RunExecuteSucceeded` | `ArchitectureRunExecuteOrchestrator` |
| `Baseline.Architecture.RunCompleted` | `Architecture.RunCompleted` | `ArchitectureRunCommitOrchestrator` |
| `Baseline.Architecture.RunFailed` | `Architecture.RunFailed` | Architecture run orchestrators, `ArchitectureRunService` |
| `Baseline.Architecture.RunQualityGateRejected` | `Architecture.RunQualityGateRejected` | `ArchitectureRunExecuteOrchestrator` (agent-output quality gate blocks execute completion) |
| `Baseline.Governance.ApprovalRequestSubmitted` | `Governance.ApprovalRequestSubmitted` | `GovernanceWorkflowService` |
| `Baseline.Governance.ApprovalRequestApproved` | `Governance.ApprovalRequestApproved` | `GovernanceWorkflowService` |
| `Baseline.Governance.ApprovalRequestRejected` | `Governance.ApprovalRequestRejected` | `GovernanceWorkflowService` |
| `Baseline.Governance.ApprovalRequestChangesRequested` | `Governance.ApprovalRequestChangesRequested` | `GovernanceWorkflowReviewStage` |
| `Baseline.Governance.ManifestPromoted` | `Governance.ManifestPromoted` | `GovernanceWorkflowService` |
| `Baseline.Governance.EnvironmentActivated` | `Governance.EnvironmentActivated` | `GovernanceWorkflowService` |

When adding a `Baseline` constant, add a row here and bump `audit-core-const-count`.

---

## Quality assessment verification (2026-04-28)

Independent quality readiness review (weighted score **66.25%**) re-traced this matrix against orchestrator call sites. **No net-new durable audit gaps** were opened beyond the intentional baseline-vs-durable dual-channel split documented above — coordinator durable echoes remain on the critical path (`BaselineMutationAuditArchitectureDurableWriter`), and **explicit** `dbo.AuditEvents` rows for **silent** coordinator SQL mutations (`RunLegacyReadyForCommitPromoted` on `dbo.Runs.LegacyRunStatus` promotion) are layered per ADR-0012 traceability.
