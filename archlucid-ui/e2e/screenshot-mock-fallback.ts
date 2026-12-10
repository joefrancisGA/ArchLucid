/**
 * Minimal JSON for unhandled ArchLucid API GETs during `capture-all-screenshots`
 * so operator pages render empty states instead of transport errors.
 */

import { getIdentityProvidersPageBundleMockJson } from "./fixtures/identity-providers-page-bundle-mock";
import {
  getSponsorRoiExportMockJson,
  getSponsorRoiHistoryMockJson,
  getSponsorRoiSummaryMockJson,
  getGovernanceDecisionsNeededSummaryMockJson,
  getSponsorDashboardBundleMockJson,
  getTenantPilotValueReportMockJson,
} from "./fixtures/sponsor-roi-dashboard-mock";
import { getDemoSampleAuditTrailEvents } from "@/lib/demo-audit-sample-events";
import { tryStaticDemoGovernanceApprovalLineage } from "@/lib/operator-static-demo/governance-and-alerts";
import { MOCK_TRIAL_WELCOME_RUN_ID } from "./fixtures/ids";
import {
  getSecureNowHomeAssignedToMeCountMockJson,
  getSecureNowHomeInfraEvidenceDiffsMockJson,
  getSecureNowHomeInfraEvidenceSnapshotsMockJson,
  getSecureNowHomeRankedPathsMockJson,
  getSecureNowHomeRemediationFactorySummaryMockJson,
} from "./fixtures/securenow-home-mock-json";

const emptyPaged = { items: [], totalCount: 0, page: 1, pageSize: 20, hasMore: false };

const policyPackContent = {
  complianceRuleIds: [] as string[],
  complianceRuleKeys: [] as string[],
  alertRuleIds: [] as string[],
  compositeAlertRuleIds: [] as string[],
  advisoryDefaults: {} as Record<string, string>,
  metadata: {} as Record<string, string>,
};

const iso = "2025-01-01T00:00:00.000Z";

const productSummarySlice = {
  generatedUtc: iso,
  tenantId: "t1",
  workspaceId: "w1",
  projectId: "p1",
  totalSignalsInScope: 0,
  distinctRunsTouched: 0,
  topAggregateCount: 0,
  artifactTrendCount: 0,
  improvementOpportunityCount: 0,
  triageQueueItemCount: 0,
  summaryNotes: [] as string[],
};

export function getEmptyGraphViewModelJson(): unknown {
  return { nodes: [], edges: [], nodeCount: 0, edgeCount: 0, isEmpty: true };
}

export function isGraphUpstreamPath(pathname: string): boolean {
  return pathname.startsWith("/api/provenance/") || /^\/api\/graph\/runs\//.test(pathname);
}

/**
 * @param pathname — decoded request path (no query)
 * @param search — query string including `?` or empty
 */
export function getScreenshotMockFallbackGetJson(pathname: string, search: string): unknown {
  const u = new URL(`http://x${search}`);

  /** Threads list is `GET /v1/conversations?take=…` — pathname has no query; must return an array. */
  if (pathname === "/v1/conversations") {
    return [] as unknown[];
  }

  /** `GET /v1/conversations/:threadId/messages?take=…` */
  if (/^\/v1\/conversations\/[^/]+\/messages$/.test(pathname)) {
    return [] as unknown[];
  }

  if (pathname === "/v1/governance/dashboard") {
    return { pendingApprovals: [], recentDecisions: [], recentChanges: [], pendingCount: 0 };
  }

  if (pathname === "/v1/governance/decisions-needed-summary") {
    return getGovernanceDecisionsNeededSummaryMockJson();
  }

  if (pathname === "/v1/audit/event-types") {
    return [
      "RunStarted",
      "context.snapshot.created",
      "graph.snapshot.created",
      "findings.snapshot.created",
      "ManifestGenerated",
      "GovernanceApprovalApproved",
      "RunExported",
    ];
  }

  if (pathname === "/v1/audit/search") {
    const requestedTake = Math.min(
      200,
      Math.max(1, Number.parseInt(u.searchParams.get("take") ?? "200", 10) || 200),
    );
    const items = getDemoSampleAuditTrailEvents();

    return {
      items: items.slice(0, requestedTake),
      nextCursor: null,
      hasMore: false,
      requestedTake,
    };
  }

  if (pathname === "/v1/roi/sponsor-dashboard-bundle") {
    return getSponsorDashboardBundleMockJson();
  }

  if (pathname === "/v1/roi/sponsor-report") {
    return getSponsorRoiSummaryMockJson();
  }

  if (pathname === "/v1/roi/sponsor-report/export") {
    return getSponsorRoiExportMockJson();
  }

  if (pathname === "/v1/roi/sponsor-report/history") {
    return getSponsorRoiHistoryMockJson();
  }

  if (pathname === "/v1/tenant/pilot-value-report") {
    return getTenantPilotValueReportMockJson();
  }

  if (pathname === "/v1/governance/compliance-drift-trend") {
    return [
      {
        bucketUtc: "2026-04-10T00:00:00.000Z",
        changeCount: 2,
        changesByType: { Created: 2 },
        openFindingsCount: 4,
        resolvedFindingsCount: 1,
      },
      {
        bucketUtc: "2026-04-11T00:00:00.000Z",
        changeCount: 0,
        changesByType: {},
        openFindingsCount: 2,
        resolvedFindingsCount: 3,
      },
    ];
  }

  if (pathname === "/v1/governance-resolution") {
    return {
      tenantId: "t1",
      workspaceId: "w1",
      projectId: "p1",
      effectiveContent: policyPackContent,
      decisions: [],
      conflicts: [],
      notes: [] as string[],
    };
  }

  const mLineage = /^\/v1\/governance\/approval-requests\/([^/]+)\/lineage$/.exec(pathname);

  if (mLineage) {
    const approvalRequestId = mLineage[1] ?? "";
    const staticLineage = tryStaticDemoGovernanceApprovalLineage(approvalRequestId);

    if (staticLineage !== null) {
      return staticLineage;
    }

    return {
      approvalRequest: { approvalRequestId },
      run: null,
      manifest: null,
      topFindings: [] as unknown[],
      riskPosture: null,
      promotions: [] as unknown[],
    };
  }

  const mRat = /^\/v1\/governance\/approval-requests\/([^/]+)\/rationale$/.exec(pathname);

  if (mRat) {
    return { schemaVersion: 1, approvalRequestId: mRat[1], summary: "Mock", bullets: [] as string[] };
  }

  if (/^\/v1\/governance\/runs\/[^/]+\/approval-requests$/.test(pathname)) {
    return [];
  }

  if (/^\/v1\/governance\/runs\/[^/]+\/promotions$/.test(pathname) || /^\/v1\/governance\/runs\/[^/]+\/activations$/.test(pathname)) {
    return [];
  }

  if (pathname === "/v1/learning/summary") {
    return {
      generatedUtc: iso,
      themeCount: 0,
      planCount: 0,
      totalThemeEvidenceSignals: 0,
      maxPlanPriorityScore: null,
      totalLinkedSignalsAcrossPlans: 0,
    };
  }

  if (pathname === "/v1/learning/themes") {
    return { generatedUtc: iso, themes: [] as unknown[] };
  }

  const mPlan = /^\/v1\/learning\/plans\/([^/]+)$/.exec(pathname);

  if (mPlan) {
    return {
      planId: mPlan[1],
      themeId: "theme-1",
      title: "Mock plan",
      summary: "Mock",
      priorityScore: 0,
      status: "Open",
      createdUtc: iso,
      actionSteps: [] as unknown[],
      evidenceCounts: { linkedSignalCount: 0, linkedArtifactCount: 0, linkedArchitectureRunCount: 0 },
      theme: null,
    };
  }

  if (pathname === "/v1/learning/plans") {
    return { generatedUtc: iso, plans: [] as unknown[] };
  }

  if (pathname === "/v1/product-learning/summary") {
    return productSummarySlice;
  }

  if (pathname.startsWith("/v1/product-learning/improvement-opportunities")) {
    return { generatedUtc: iso, opportunities: [] as unknown[] };
  }

  if (pathname.startsWith("/v1/product-learning/artifact-outcome-trends")) {
    return { generatedUtc: iso, trends: [] as unknown[] };
  }

  if (pathname.startsWith("/v1/product-learning/triage-queue")) {
    return { generatedUtc: iso, items: [] as unknown[] };
  }

  if (pathname === "/v1/pilots/why-archlucid-snapshot") {
    return {
      generatedUtc: iso,
      demoRunId: "demo",
      runsCreatedTotal: 0,
      findingsProducedBySeverity: {} as Record<string, number>,
      auditRowCount: 0,
      auditRowCountTruncated: false,
    };
  }

  if (pathname === "/v1/pilots/scorecard") {
    return {
      tenantId: "00000000-0000-0000-0000-000000000001",
      totalRunsCommitted: 0,
      totalManifestsCreated: 0,
      totalFindingsResolved: 0,
      averageTimeToManifestMinutes: null,
      totalAuditEventsGenerated: 0,
      totalGovernanceApprovalsCompleted: 0,
      firstCommitUtc: null,
      daysSinceFirstCommit: null,
      baselines: null,
      roiEstimate: null,
    };
  }

  if (pathname === "/v1/tenant/measured-roi") {
    return {
      snapshot: {
        generatedUtc: iso,
        demoRunId: "demo",
        runsCreatedTotal: 0,
        findingsProducedBySeverity: {},
        auditRowCount: 0,
        auditRowCountTruncated: false,
      },
      monthlyCostEstimate: null,
      disclaimer: "Mock",
    };
  }

  if (pathname === "/v1/tenant/exec-digest-preferences") {
    return { digestCadence: "None", channels: [] as string[], topics: [] as string[] };
  }

  if (pathname === "/v1/integrations/teams/page-bundle") {
    return {
      connection: {
        tenantId: "e2e-mock-tenant",
        isConfigured: false,
        label: null,
        keyVaultSecretName: null,
        enabledTriggers: [] as string[],
        updatedUtc: iso,
      },
      triggerCatalog: [] as string[],
    };
  }

  if (pathname.startsWith("/v1/integrations/teams/")) {
    if (pathname.includes("triggers")) {
      return [] as string[];
    }

    return { webhookUrl: null, isEnabled: false };
  }

  if (pathname === "/v1/retrieval/search") {
    return [] as unknown[];
  }

  if (pathname === "/v1/pilots/runs/recent-deltas") {
    // Mirrors ArchLucid.Contracts.Pilots.RecentPilotRunDeltasResponse — delta panels
    // hide on returnedCount 0; a shape without `items` crashes review-detail consumers.
    return {
      items: [] as unknown[],
      requestedCount: 0,
      returnedCount: 0,
      medianTotalFindings: null,
      medianTimeToCommittedManifestTotalSeconds: null,
      medianLlmCallCount: null,
    };
  }

  const pilotRunDeltasMatch = /^\/v1\/pilots\/runs\/([^/]+)\/pilot-run-deltas$/.exec(pathname);

  if (pilotRunDeltasMatch) {
    return {
      timeToCommittedManifestTotalSeconds: 4 * 3600,
      manifestCommittedUtc: "2026-04-15T12:00:00.000Z",
      runCreatedUtc: "2026-04-15T08:00:00.000Z",
      findingsBySeverity: [] as unknown[],
      auditRowCount: 12,
      auditRowCountTruncated: false,
      llmCallCount: 0,
      topFindingSeverity: null,
      topFindingId: null,
      topFindingEvidenceChain: null,
      isDemoTenant: true,
    };
  }

  if (pathname === "/v1/tenant/trial-status") {
    return {
      status: "Active",
      trialStartUtc: "2026-04-14T12:00:00.000Z",
      trialExpiresUtc: "2026-04-28T12:00:00.000Z",
      daysRemaining: 7,
      trialRunsUsed: 1,
      trialRunsLimit: 5,
      trialSeatsUsed: 1,
      trialSeatsLimit: 3,
      trialWelcomeRunId: MOCK_TRIAL_WELCOME_RUN_ID,
      firstCommitUtc: "2026-04-15T12:00:00.000Z",
      baselineReviewCycleHours: 16,
      baselineReviewCycleSource: "team estimate",
      baselineReviewCycleCapturedUtc: "2026-04-14T12:00:00.000Z",
    };
  }

  if (pathname === "/v1/pilots/runs/roi-bulletin") {
    return { html: "<p>Mock</p>" };
  }

  if (/^\/v1\/authority\/projects\/[^/]+\/runs$/.test(pathname) && u.searchParams.has("take") && !u.searchParams.has("page")) {
    return [
      {
        runId: "e2e-fixture-run-001",
        projectId: u.searchParams.get("projectId") ?? "default",
        description: "Mock",
        createdUtc: iso,
        goldenManifestId: "f0000001-0000-4000-8000-000000000001",
      },
    ];
  }

  if (/^\/v1\/architecture\/runs\/[^/]+\/provenance$/.test(pathname)) {
    const m = /^\/v1\/architecture\/runs\/([^/]+)\/provenance$/.exec(pathname);

    return { runId: m?.[1] ?? "r1", nodes: [] as unknown[], edges: [] as unknown[], timeline: [] as unknown[], traceabilityGaps: [] as string[] };
  }

  const scopedInspect = /^\/v1\/architecture\/run\/([^/]+)\/findings\/([^/]+)\/inspect$/u.exec(pathname);

  if (scopedInspect !== null) {
    const urlRunId = scopedInspect[1] ?? "";
    const findingIdSegment = scopedInspect[2] ?? "";

    return {
      findingId: findingIdSegment,
      typedPayload: null,
      decisionRuleId: null,
      decisionRuleName: null,
      evidence: [] as unknown[],
      auditRowId: null,
      runId: urlRunId,
      manifestVersion: null,
    };
  }

  if (/^\/v1\/findings\/[^/]+\/inspect$/u.test(pathname)) {
    const segments = pathname.split("/");
    const id = segments.length > 4 ? segments[3] ?? "f1" : "f1";

    return {
      findingId: id,
      typedPayload: null,
      decisionRuleId: null,
      decisionRuleName: null,
      evidence: [] as unknown[],
      auditRowId: null,
      runId: "r1",
      manifestVersion: null,
    };
  }

  if (/\/v1\/explain\/runs\/[^/]+\/findings\/[^/]+\/explainability$/.test(pathname)) {
    return { runId: "r1", findingId: "f1", narrative: "Mock", trustDimensions: [] as unknown[] };
  }

  if (/\/evidence-chain$/.test(pathname) && pathname.includes("/explain/")) {
    return { runId: "r1", findingId: "f1", links: [] as unknown[] };
  }

  if (/\/llm-audit$/.test(pathname) && pathname.includes("/findings/")) {
    return { runId: "r1", findingId: "f1", entries: [] as unknown[] };
  }

  if (pathname.startsWith("/v1/alert-rules")) {
    if (u.searchParams.get("page")) {
      return emptyPaged;
    }

    return [] as unknown[];
  }

  if (pathname.startsWith("/v1/composite-alert-rules")) {
    return [] as unknown[];
  }

  if (pathname.startsWith("/v1/alert-routing-subscriptions")) {
    if (pathname.includes("attempts")) {
      return emptyPaged;
    }

    return [] as unknown[];
  }

  if (pathname === "/v1/digest-subscriptions" || pathname.startsWith("/v1/digest-subscriptions/")) {
    if (pathname.includes("attempts")) {
      return emptyPaged;
    }

    return [] as unknown[];
  }

  if (pathname.startsWith("/v1/advisory-scheduling/")) {
    if (pathname.includes("executions")) {
      return [] as unknown[];
    }

    if (pathname.match(/\/run$/)) {
      return { executionId: "e1" };
    }

    if (/\/digests\/[^/]+$/.test(pathname) && !pathname.endsWith("/digests")) {
      return { digestId: "d1", title: "Mock", bodyPreview: "Mock", createdUtc: iso };
    }

    if (pathname.includes("digests")) {
      return [] as unknown[];
    }

    if (pathname.includes("schedules")) {
      return [] as unknown[];
    }
  }

  if (pathname === "/v1/recommendation-learning/latest") {
    return {
      tenantId: "t1",
      workspaceId: "w1",
      projectId: "p1",
      generatedUtc: iso,
      categoryStats: [] as unknown[],
      urgencyStats: [] as unknown[],
      signalTypeStats: [] as unknown[],
      categoryWeights: {},
      urgencyWeights: {},
      signalTypeWeights: {},
      notes: [] as string[],
    };
  }

  if (pathname.startsWith("/v1/evolution/")) {
    if (pathname.includes("/candidates")) {
      return { candidates: [] as unknown[] };
    }

    if (pathname.includes("/results/")) {
      return {
        candidate: {
          candidateChangeSetId: "c1",
          sourcePlanId: "p1",
          status: "Mock",
          title: "Mock",
          summary: "Mock",
          derivationRuleVersion: "1",
          createdUtc: iso,
        },
        planSnapshotJson: "{}",
        simulationRuns: [] as unknown[],
      };
    }
  }

  if (pathname.includes("/governance/") && pathname.includes("findings")) {
    return emptyPaged;
  }

  if (/\/v1\/explain\/runs\/.+\/detail$/.test(pathname)) {
    return { runId: "r1", sections: [] as unknown[] };
  }

  if (pathname.includes("/pipeline-timeline")) {
    return [] as unknown[];
  }

  /** `getRunStageTimeline` expects a JSON array — not a paged envelope. */
  if (pathname.includes("/stage-timeline")) {
    return [] as unknown[];
  }

  if (pathname.includes("/traces") && pathname.includes("architecture")) {
    return { items: [] as unknown[], nextCursor: null };
  }

  if (pathname.includes("agent-evaluation")) {
    return {
      runId: "r1",
      evaluatedAtUtc: new Date().toISOString(),
      advisoryCurrent: {
        authority: "advisoryCurrent",
        scores: [],
        tracesSkippedCount: 0,
        averageStructuralCompletenessRatio: null,
        averageSemanticScore: null,
      },
    };
  }

  if (pathname.startsWith("/v1/admin/")) {
    if (pathname.includes("identity-providers-page-bundle")) {
      return getIdentityProvidersPageBundleMockJson();
    }

    if (pathname.includes("users")) {
      return { users: [] as unknown[] };
    }

    if (pathname.includes("config-summary") || pathname.includes("configuration/summary")) {
      return { keys: [] as unknown[] } as unknown;
    }

    if (pathname.includes("llm-monthly-dollar-budget-status")) {
      return {
        monthlyBudgetMonitoringActive: true,
        blocksAdditionalLlmExecution: false,
        utcMonth: "2026-05",
        hardCutoffUsdPerUtcMonth: 100,
        effectiveHardCapUsd: 100,
        purchasedCapBumpUsd: 0,
        estimatedUsdPressure: 42,
        assumedNextCallReservationUsd: 1,
        hardCapUtilizationFraction: 0.42,
        warnFraction: 0.75,
      } as unknown;
    }

    if (pathname.includes("support-bundle")) {
      return { requestId: "mock" } as unknown;
    }

    if (pathname.includes("security-trust") || pathname.includes("publications")) {
      return { items: [] as unknown[] } as unknown;
    }

    return { status: "Unknown", entries: [] as unknown[] } as unknown;
  }

  if (pathname === "/v1/infra-evidence/remediation-factory/summary") {
    return getSecureNowHomeRemediationFactorySummaryMockJson();
  }

  if (pathname === "/v1/governance/risk-register/assigned-to-me-count") {
    return getSecureNowHomeAssignedToMeCountMockJson();
  }

  if (pathname === "/v1/infra-evidence/snapshots") {
    return getSecureNowHomeInfraEvidenceSnapshotsMockJson();
  }

  const infraSnapshotDiffsMatch = /^\/v1\/infra-evidence\/snapshots\/[^/]+\/diffs$/.exec(pathname);

  if (infraSnapshotDiffsMatch !== null) {
    return getSecureNowHomeInfraEvidenceDiffsMockJson();
  }

  if (pathname === "/v1/operational-security/paths/ranked") {
    return getSecureNowHomeRankedPathsMockJson();
  }

  if (pathname === "/v1/diagnostics/workspace-ai-availability") {
    return {
      isAvailable: true,
      validated: true,
      aiSource: "simulator",
      summary: "Mock workspace AI availability for buyer-polished screenshots.",
      asOfUtc: new Date().toISOString(),
      checks: [],
      debug: {},
    } as unknown;
  }

  if (pathname === "/v1/diagnostics/operator-task-success-rates" || pathname.startsWith("/v1/diagnostics/")) {
    if (pathname.includes("sponsor")) {
      return { show: false } as unknown;
    }

    return { windowNote: "Mock", firstRunCommittedTotal: 0, firstSessionCompletedTotal: 0, firstRunCommittedPerSessionRatio: 0 } as unknown;
  }

  if (pathname.startsWith("/v1/onboarding/")) {
    return { step: "Start", completed: false } as unknown;
  }

  if (pathname.startsWith("/v1/alert-tuning/") || pathname.startsWith("/v1/alert-simulation/")) {
    return { result: "mock" } as unknown;
  }

  if (pathname.startsWith("/v1/advisory/")) {
    if (pathname.includes("recommendations")) {
      return { items: [] as unknown[] } as unknown;
    }

    if (pathname.includes("improvements")) {
      return { items: [] as unknown[] } as unknown;
    }

    return [] as unknown[];
  }

  if (pathname.match(/^\/v1\/replay/) || pathname.startsWith("/v1/threads")) {
    return { runId: "r1", events: [] as unknown[], textExport: null } as unknown;
  }

  if (pathname.startsWith("/v1/")) {
    if (pathname.includes("search") || pathname.includes("items") || pathname.endsWith("/list")) {
      if (u.searchParams.get("page")) {
        return emptyPaged;
      }

      return [] as unknown[];
    }
  }

  return { items: [] as unknown[], totalCount: 0, page: 1, pageSize: 20, hasMore: false } as unknown;
}
