import type { SponsorTimeRange } from "@/lib/sponsor/sponsor-time-range";
import type { RunsByProjectPagedParams } from "@/lib/query/runs-by-project-paged-params";
import type { OperatorScopeQueryKey } from "@/lib/operator/operator-scope-query-key";

export const operatorQueryKeys = {
  /** Account-wide preferences — shared across root ColorModePreferenceProvider and operator shell (TB-2303). */
  userPreferences: ["user", "preferences"] as const,
  userAttentionSummary: ["user", "attention-summary"] as const,
  tenantTrialStatus: ["operator", "tenant", "trial-status"] as const,
  tenantBrandingPresentation: (context: string) =>
    ["operator", "tenant", "branding-presentation", context] as const,
  tenantBrandingAdmin: ["operator", "tenant", "branding-admin"] as const,
  tenantWorkspacesList: (scope: OperatorScopeQueryKey) =>
    ["operator", "tenant", "workspaces", scope] as const,
  tenantCostSettings: ["operator", "tenant", "cost-settings"] as const,
  tenantWorkOwnershipDeletePolicy: ["operator", "tenant", "work-ownership-delete-policy"] as const,
  agentOutputQualityGateMode: ["operator", "admin", "agent-output-quality-gate-mode"] as const,
  findingEngineControls: ["operator", "admin", "finding-engine-controls"] as const,
  tenantUsageStatus: ["operator", "tenant", "usage-status"] as const,
  billingSubscriptionStatus: ["operator", "tenant", "billing-subscription-status"] as const,
  operatorStickinessSnapshot: ["operator", "tenant", "stickiness-snapshot"] as const,
  adminConfigLintSummary: ["operator", "admin", "config-lint-summary"] as const,
  adminUsersDirectory: ["operator", "admin", "users-directory"] as const,
  adminIdentityProvidersPageBundle: ["operator", "admin", "identity-providers-page-bundle"] as const,
  adminPrerequisitesCloudSummary: ["operator", "admin", "prerequisites-cloud-summary"] as const,
  adminOutboxDiagnostics: ["operator", "admin", "outbox-diagnostics"] as const,
  pilotScorecard: (scope: OperatorScopeQueryKey) => ["operator", "pilots", "scorecard", scope] as const,
  operatorAiQualitySnapshot: ["operator", "assistant", "ai-quality-snapshot"] as const,
  firstPilotProofStatusSnapshot: ["operator", "first-pilot", "proof-status-snapshot"] as const,
  operatorTaskSuccessRates: ["operator", "diagnostics", "task-success-rates"] as const,
  // Do not hydrate the old summary-only entries into the classified response cache.
  healthReadySummary: ["operator", "health", "ready-summary", "classified-v1"] as const,
  devTestingQuickJumpSnapshot: (runIdsKey: string) =>
    ["operator", "dev-testing", "quick-jump", runIdsKey] as const,
  tenantCatalogMigrationStatus: ["operator", "tenant", "catalog-migration-status"] as const,
  operatorShellStatus: (scope: OperatorScopeQueryKey) =>
    ["operator", "shell-status", scope] as const,
  llmMonthlyBudgetStatus: ["operator", "llm", "monthly-budget-status"] as const,
  adminAiUsageDashboard: ["operator", "admin", "ai-usage-dashboard"] as const,
  sponsorRoiSummary: ["operator", "roi", "sponsor-report"] as const,
  sponsorDashboardBundle: (scope: OperatorScopeQueryKey) =>
    ["operator", "roi", "sponsor-dashboard-bundle", scope] as const,
  sponsorDashboardBundlePrefix: ["operator", "roi", "sponsor-dashboard-bundle"] as const,
  // Prefix-matches sponsorRoiSummary so refreshDashboard invalidation also refreshes these.
  sponsorRoiSummaryHistory: ["operator", "roi", "sponsor-report", "history"] as const,
  sponsorRoiSummaryExport: ["operator", "roi", "sponsor-report", "export"] as const,
  sqlBackupRegionVerification: ["operator", "sponsor", "sql-backup-region-verification"] as const,
  executiveNextActionInputs: (scope: OperatorScopeQueryKey, range: SponsorTimeRange) =>
    ["operator", "roi", "next-action-inputs", scope, range] as const,
  complianceDriftTrend30d: (scope: OperatorScopeQueryKey) =>
    ["operator", "governance", "compliance-drift-trend", "30d", scope] as const,
  complianceDriftTrendRange: (scope: OperatorScopeQueryKey, fromUtc: string, toUtc: string) =>
    ["operator", "governance", "compliance-drift-trend", scope, { fromUtc, toUtc }] as const,
  governancePrecommitBlockedCount: (fromUtcIso: string, toUtcIso: string) =>
    ["operator", "governance", "precommit-blocked-count", { fromUtcIso, toUtcIso }] as const,
  workspaceHealthPrecommitAuditCounts30d:
    ["operator", "workspace-health", "precommit-audit-counts", "30d"] as const,
  pilotValueReport: (scope: OperatorScopeQueryKey, fromUtc: string, toUtc: string) =>
    ["operator", "pilots", "value-report", scope, { fromUtc, toUtc }] as const,
  operatorNextBestActions: (scope: OperatorScopeQueryKey) =>
    ["operator", "tenant", "next-best-actions", scope] as const,
  governanceDecisionsNeededSummary: (projectId?: string) =>
    ["operator", "governance", "decisions-needed-summary", projectId ?? "workspace"] as const,
  governancePosture: (projectId?: string) =>
    ["operator", "governance", "posture", projectId ?? "workspace"] as const,
  governanceDashboard: (maxPending: number, maxDecisions: number, maxChanges: number) =>
    ["operator", "governance", "dashboard", { maxPending, maxDecisions, maxChanges }] as const,
  governanceApprovalRequests: (runId: string) =>
    ["operator", "governance", "approval-requests", runId] as const,
  governancePromotions: (runId: string) => ["operator", "governance", "promotions", runId] as const,
  governanceActivations: (runId: string) => ["operator", "governance", "activations", runId] as const,
  governanceReviewContext: (runId: string) =>
    ["operator", "governance", "review-context", runId] as const,
  governanceReviewsAwaitingAction: (scope: OperatorScopeQueryKey) =>
    ["operator", "governance", "reviews-awaiting-action", scope] as const,
  governanceFindingsQueue: (
    scope: OperatorScopeQueryKey,
    useCuratedDemoSpine: boolean,
    productLineId: string = "architecture",
  ) =>
    ["operator", "governance", "findings-queue", scope, { useCuratedDemoSpine, productLineId }] as const,
  governanceAssignedToMeFindingsQueue: (scope: OperatorScopeQueryKey) =>
    ["operator", "governance", "findings-queue", "assigned-to-me", scope] as const,
  governanceAssignedToMeFindingsCount: (scope: OperatorScopeQueryKey) =>
    ["operator", "governance", "findings-queue", "assigned-to-me-count", scope] as const,
  corePilotCommitContext: ["operator", "core-pilot", "commit-context"] as const,
  corePilotCommitContextQueryKey: (seedRunIds: readonly string[] | null) =>
    seedRunIds === null
      ? operatorQueryKeys.corePilotCommitContext
      : ([...operatorQueryKeys.corePilotCommitContext, { seedRunIds }] as const),
  corePilotTeamChecklist: ["operator", "tenant", "core-pilot-team-checklist"] as const,
  pilotRecentDeltas: (scope: OperatorScopeQueryKey, count: number) =>
    ["operator", "pilots", "recent-deltas", scope, { count }] as const,
  pilotRunDeltas: (scope: OperatorScopeQueryKey, runId: string) =>
    ["operator", "pilots", "run-deltas", scope, runId] as const,
  runsByProjectPaged: (params: RunsByProjectPagedParams) => ["operator", "runs", "paged", params] as const,
  nextReviewRuns: (scope: string | null, anchorRunId: string) =>
    ["operator", "runs", "next-review-footer", scope, anchorRunId] as const,
  askProjectRuns: (projectId: string) => ["operator", "ask", "project-runs", projectId] as const,
  architectureDigestsBrowse: (scope: OperatorScopeQueryKey, take: number) =>
    ["operator", "digests", "architecture-list", scope, { take }] as const,
  digestSubscriptions: (scope: OperatorScopeQueryKey) =>
    ["operator", "digests", "subscriptions", scope] as const,
  digestSubscriptionDeliveryAttempts: (
    scope: OperatorScopeQueryKey,
    subscriptionId: string,
    refreshToken: number,
  ) =>
    ["operator", "digests", "subscription-attempts", scope, subscriptionId, refreshToken] as const,
  helpTopicMarkdown: (slug: string) => ["operator", "help", "topic-markdown", slug] as const,
  architectureDraft: (draftId: string) =>
    ["operator", "architecture", "draft", draftId] as const,
  architectureDraftList: (scopeKey: string) =>
    ["operator", "architecture", "draft-list", scopeKey] as const,
  architectureIdentity: (architectureId: string) =>
    ["operator", "architecture", "identity", architectureId] as const,
  architectureSealDelta: (architectureId: string) =>
    ["operator", "architecture", "seal-delta", architectureId] as const,
  architectureDeskDiagramSources: (latestReviewId: string) =>
    ["operator", "architecture", "desk-diagram-sources", latestReviewId] as const,
  diagramVisionHostEnabled: (runId: string) =>
    ["operator", "architecture", "diagram-vision-host-enabled", runId] as const,
  architectureInventoryBinding: (architectureId: string) =>
    ["operator", "architecture", "inventory-binding", architectureId] as const,
  architectureShares: (architectureId: string) =>
    ["operator", "architecture", "shares", architectureId] as const,
  infraEvidenceSnapshotsList: (page: number, pageSize: number) =>
    ["operator", "infra-evidence", "snapshots", { page, pageSize }] as const,
  architectureIdentityList: (
    scope: OperatorScopeQueryKey,
    page: number,
    pageSize: number,
    includeArchived: boolean,
  ) =>
    ["operator", "architecture", "identity-list", scope, { page, pageSize, includeArchived }] as const,
  helpDocsIndex: ["operator", "help", "docs-index"] as const,
  marketingPublicPricing: ["marketing", "pricing-json"] as const,
  pilotOutcomeSummary: ["operator", "pilots", "outcome-summary"] as const,
  recurrenceSchedulePreview: (cron: string) =>
    ["operator", "governance", "recurrence-preview", cron] as const,
  advisoryRecommendations: (scope: OperatorScopeQueryKey, runId: string) =>
    ["operator", "advisory", "recommendations", scope, runId] as const,
  conversationThreads: (take: number) => ["operator", "conversations", "threads", { take }] as const,
  tenantHomepageSettings: ["operator", "tenant", "homepage-settings"] as const,
  featuredCompletedSampleCandidates: ["operator", "tenant", "homepage-settings", "eligible-samples"] as const,
  patternLibraryInsightCards: ["operator", "analytics", "pattern-insight-cards"] as const,
  alertsInboxPage: (
    scope: OperatorScopeQueryKey,
    params: { readonly statusFilter: string | null; readonly cursor: string },
  ) => ["operator", "alerts", "inbox-page", scope, params] as const,
  alertsInboxSummary: (scope: OperatorScopeQueryKey) =>
    ["operator", "alerts", "inbox-summary", scope] as const,
  /** Hub aggregates for /administration/notifications — must not share alertsInboxSummary cache shape. */
  notificationChannelDeliverySnapshot: (scope: OperatorScopeQueryKey) =>
    ["operator", "administration", "notifications", "channel-delivery-snapshot", scope] as const,
  alertsInboxWorkspaceContext: (scope: OperatorScopeQueryKey) =>
    ["operator", "alerts", "workspace-context", scope] as const,
  alertRulesList: (scope: OperatorScopeQueryKey) =>
    ["operator", "alerts", "rules-list", scope] as const,
  alertRoutingSubscriptions: (scope: OperatorScopeQueryKey) =>
    ["operator", "alerts", "routing-subscriptions", scope] as const,
  compositeAlertRulesList: (scope: OperatorScopeQueryKey) =>
    ["operator", "alerts", "composite-rules-list", scope] as const,
  auditEventsSearch: (
    scope: OperatorScopeQueryKey,
    filters: Record<string, string>,
    cursor: string | null,
  ) => ["operator", "audit", "events-search", scope, filters, { cursor }] as const,
  quickScanStatus: ["marketing", "quick-scan", "status"] as const,
  extractUploadBaselineArtifacts: ["operator", "extract-upload", "baseline-artifacts"] as const,
  tenantIdentityProviderConfiguration: ["operator", "admin", "tenant-identity-provider-configuration"] as const,
  architectureIntelligenceSourceContext: (scope: OperatorScopeQueryKey, runId: string) =>
    ["operator", "architecture-intelligence", "source-context", scope, runId] as const,
  architectureIntelligenceRunModel: (runId: string) =>
    ["operator", "architecture-intelligence", "run-model", runId] as const,
  runRetrievalGrounding: (runId: string) => ["operator", "runs", "retrieval-grounding", runId] as const,
  effectivePolicyPacks: ["operator", "governance", "effective-policy-packs"] as const,
  effectivePolicyContent: ["operator", "governance", "effective-policy-content"] as const,
  runSummary: (runId: string) => ["operator", "runs", "summary", runId] as const,
  evidenceTrailTrace: (scope: OperatorScopeQueryKey, runId: string) =>
    ["operator", "evidence-graph", "trace", scope, runId] as const,
  runAgentEvaluation: (runId: string) => ["operator", "runs", "agent-evaluation", runId] as const,
  architectureDecisionRegister: (projectId: string, filtersKey: string) =>
    ["operator", "governance", "decision-register", projectId, filtersKey] as const,
  runDetailWorkspaceContextBundle: (runId: string) =>
    ["operator", "runs", "workspace-context-bundle", runId] as const,
  policyPackVersions: (packId: string) => ["operator", "governance", "policy-pack-versions", packId] as const,
  policyPackVersionDetail: (packId: string, version: string) =>
    ["operator", "governance", "policy-pack-version", packId, version] as const,
  policyPackDetailPage: (packId: string) => ["operator", "governance", "policy-pack-detail-page", packId] as const,
  policyPacksList: (scope: OperatorScopeQueryKey) =>
    ["operator", "governance", "policy-packs-list", scope] as const,
  compareRunsEndToEnd: (baselineRunId: string, targetRunId: string) =>
    ["operator", "compare", "end-to-end", baselineRunId, targetRunId] as const,
  compareGovernanceDiff: (baselineRunId: string, targetRunId: string) =>
    ["operator", "compare", "governance-diff", baselineRunId, targetRunId] as const,
  runExportHistory: (runId: string) => ["operator", "runs", "export-history", runId] as const,
  exportRecord: (exportRecordId: string) => ["operator", "runs", "export-record", exportRecordId] as const,
  runComparisonHistory: (runId: string) => ["operator", "compare", "run-history", runId] as const,
  comparisonRecord: (comparisonRecordId: string) =>
    ["operator", "compare", "record", comparisonRecordId] as const,
  comparisonSummary: (comparisonRecordId: string) =>
    ["operator", "compare", "summary", comparisonRecordId] as const,
  governanceRiskExceptions: (projectId: string) =>
    ["operator", "governance", "risk-exceptions", projectId] as const,
  governanceRecurrenceSchedules: () => ["operator", "governance", "recurrence-schedules"] as const,
  governanceScopeCoverage: () => ["operator", "governance", "scope-coverage"] as const,
  compareAgentResults: (leftRunId: string, rightRunId: string) =>
    ["operator", "compare", "agents", leftRunId, rightRunId] as const,
  exportLineageVerify: (runId: string) => ["operator", "runs", "export-lineage-verify", runId] as const,
  exportRecordCompare: (leftExportRecordId: string, rightExportRecordId: string) =>
    ["operator", "compare", "export-records", leftExportRecordId, rightExportRecordId] as const,
  exportRecordComparisonHistory: (exportRecordId: string) =>
    ["operator", "compare", "export-record-history", exportRecordId] as const,
  comparisonSearch: (query: Record<string, string | number | undefined>) =>
    ["operator", "compare", "search", query] as const,
  governanceRealizedValueAttestation: () => ["operator", "governance", "realized-value-attestation"] as const,
  governanceApprovalRationale: (approvalRequestId: string) =>
    ["operator", "governance", "approval-rationale", approvalRequestId] as const,
  architectureRequest: (requestId: string) => ["operator", "architecture", "request", requestId] as const,
  azureBoardsWorkItemTypes: (projectName: string) =>
    ["operator", "integrations", "azure-boards", "work-item-types", projectName] as const,
  policyPackRuleTemplates: ["operator", "governance", "policy-pack-rule-templates"] as const,
  whyArchLucidPageBundle: (reloadNonce: number) =>
    ["operator", "why-archlucid", "page-bundle", reloadNonce] as const,
  whyArchLucidEvidence: (runId: string) => ["operator", "why-archlucid", "evidence", runId] as const,
  recurrenceScheduleRunsPreview: (cron: string, count: number) =>
    ["operator", "governance", "recurrence-runs-preview", cron, { count }] as const,
  sponsorRoiAggregates: ["operator", "analytics", "sponsor-roi-aggregates"] as const,
  digestDeliveryAttemptsBatch: (digestIdsKey: string) =>
    ["operator", "digests", "delivery-attempts-batch", digestIdsKey] as const,
  tenantIntegrationsOperations: ["operator", "tenant", "integrations-operations"] as const,
  draftBranchQuota: (draftId: string) => ["operator", "draft-intake", "branch-quota", draftId] as const,
  tenantBaselineRoi: ["operator", "tenant", "baseline-roi"] as const,
  findingProvenance: (runId: string, findingId: string) =>
    ["operator", "findings", "provenance", runId, findingId] as const,
  findingLlmAudit: (runId: string, findingId: string) =>
    ["operator", "findings", "llm-audit", runId, findingId] as const,
  approvalRequestLineage: (approvalRequestId: string) =>
    ["operator", "governance", "approval-lineage", approvalRequestId] as const,
  runStageTimeline: (runId: string) => ["operator", "runs", "stage-timeline", runId] as const,
  architectureTelemetryRoi: ["operator", "architecture", "telemetry-roi"] as const,
  agentExecutionCostPreview: (previewUrl: string) =>
    ["operator", "wizard", "agent-execution-cost-preview", previewUrl] as const,
  modelEngineSelectionOptions: ["operator", "architecture", "model-engine-selection-options"] as const,
  priorSameRequestCompareFallback: (runId: string) =>
    ["operator", "compare", "prior-same-request-fallback", runId] as const,
  policyPackVisualBuilderContext: (projectId: string) =>
    ["operator", "governance", "policy-pack-visual-builder", projectId] as const,
  draftArchitectureBrief: (architectureId: string) =>
    ["operator", "architecture", "draft-brief", architectureId] as const,
  newRunWizardCommittedProbe: ["operator", "wizard", "new-run-committed-probe"] as const,
};
