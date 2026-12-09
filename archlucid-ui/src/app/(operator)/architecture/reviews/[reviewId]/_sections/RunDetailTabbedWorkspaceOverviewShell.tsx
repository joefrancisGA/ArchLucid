import { Suspense } from "react";

import {
  RunDetailColdOpenOrientationDeferred,
  RunDetailFirstScreenProofStatusClientDeferred,
  RunDetailMidDeferredSections,
  RunDetailMidDeferredSkeleton,
  RunDetailOverviewPanelClientDeferred,
  RunDetailOutcomeCardsDeferred,
  RunDetailSponsorBottomLineDeferred,
  RunDetailSponsorReportCtaCardDeferred,
  RunDetailWorkspaceBlockingBannerDeferred,
  RunDetailWorkspaceSummaryStripDeferred,
} from "./RunDetailTabbedWorkspaceDeferredImports";
import type { RunDetailPageModel } from "./run-detail-page-model";
import type { RunDetailPresentation } from "./run-detail-page-presentation";
import { RunDetailDetailedOutcomeCardsDisclosure } from "./RunDetailDetailedOutcomeCardsDisclosure";
import { deriveDecisionSnapshotSuppressedReason, isReviewPipelineIncomplete } from "@/lib/run-detail-workspace-derive";
import { isAssertedTransparencyTrailEmpty } from "@/lib/feasibility/transparency-trail-completeness";
import {
  resolveRunDetailOutcomeCardsFindingCountDisplay,
  resolveRunDetailOutcomeCardsMaterialFindingTitleDisplay,
} from "./run-detail-outcome-cards-finding-count";
import { shouldShowOverviewDemotedSponsorReportCta } from "./run-detail-overview-demoted-sponsor-cta";
import { shouldSkipLiveAuthorityRunScopedApi } from "@/lib/operator-static-demo/run-scoped-live-api";

export type RunDetailTabbedWorkspaceOverviewShellInput = {
  readonly model: RunDetailPageModel;
  readonly presentation: RunDetailPresentation;
};

/** Composes the overview tab panel for the tabbed run-detail workspace. */
export function composeRunDetailTabbedWorkspaceOverviewShell(
  input: RunDetailTabbedWorkspaceOverviewShellInput,
): React.JSX.Element {
  const m = input.model;
  const p = input.presentation;
  const {
    architectureSummaryTitle,
    blockingApprovalCount,
    buyerFinalizedPackage,
    deferredContext,
    evidenceInventoryCount,
    executiveBottomLineContent,
    findingsSummaryLine,
    governanceOutcomeLine,
    hasSubmittedArchitecture,
    materialSeverityLine,
    recommendedActions,
    reviewDisplayTitle,
    reviewOwnerLabel,
    reviewStatusSummary,
    hasFindingsSnapshot,
    quickDecisionFindings,
    severityCounts,
    submittedArchitectureText,
    workspaceStatus,
  } = p;

  const outcomeCardsFindingCountDisplay = resolveRunDetailOutcomeCardsFindingCountDisplay(
    m.findingCountDisplay,
    quickDecisionFindings,
  );
  const outcomeCardsMaterialFindingTitleDisplay =
    resolveRunDetailOutcomeCardsMaterialFindingTitleDisplay(quickDecisionFindings);

  const outcomeCardsEl = (
    <RunDetailOutcomeCardsDeferred
      runId={m.resolvedDetail.run.runId}
      manifestId={m.manifestId}
      artifactCount={m.artifacts.length}
      findingCountDisplay={outcomeCardsFindingCountDisplay}
      materialFindingTitleDisplay={outcomeCardsMaterialFindingTitleDisplay}
      warningCountDisplay={m.warningCountDisplay}
      hasGoldenManifest={Boolean(m.manifestId)}
      unresolvedIssueCountDisplay={m.manifestSummary?.unresolvedIssueCount ?? null}
      aggregateRiskPosture={m.explanationSummary?.riskPosture ?? null}
      governanceGateLabel={m.governanceGateLabel}
      governanceGateOperatorLabel={m.governanceGateOperatorLabel}
      authorityLifecyclePhase={m.resolvedDetail.authorityLifecyclePhase ?? null}
      showcasePolicyPackStrip={p.showcasePolicyPackStrip}
      degradedFindingCoverage={m.resolvedDetail.degradedFindingCoverage === true}
      failedEngineLabels={p.findingCoverageSummary?.failedEngineLabels ?? []}
      findingCoverageSummary={p.findingCoverageSummary}
      pagePrimaryOwnedElsewhere
    />
  );

  const executiveBottomLineEl =
    blockingApprovalCount === 0 ? (
      <RunDetailSponsorBottomLineDeferred content={executiveBottomLineContent} />
    ) : null;
  const feasibilityVerdict =
    m.manifestSummary?.feasibilityVerdict ?? m.manifestSummaryForUi?.feasibilityVerdict ?? null;
  const assertedTrailEmpty = isAssertedTransparencyTrailEmpty(feasibilityVerdict?.transparencyTrail ?? null);
  const decisionSnapshotSuppressedReason = deriveDecisionSnapshotSuppressedReason(workspaceStatus);
  const showDetailedOutcomeCards = !isReviewPipelineIncomplete(workspaceStatus);

  return (
    <div key="review-detail-overview-panel" className="space-y-4">
      <RunDetailColdOpenOrientationDeferred
        runId={m.resolvedDetail.run.runId}
        packageTitle={reviewDisplayTitle}
        packageOwnerLabel={reviewOwnerLabel}
        workspaceStatus={workspaceStatus}
      />
      {blockingApprovalCount !== null && blockingApprovalCount > 0 ? (
        <RunDetailWorkspaceBlockingBannerDeferred blockingCount={blockingApprovalCount} />
      ) : null}
      <RunDetailWorkspaceSummaryStripDeferred
        runId={m.resolvedDetail.run.runId}
        reconcileGovernanceOutcomeForProofGate={Boolean(m.manifestId)}
        liveRunRecordVerified={!m.usedStaticDemoRun || shouldSkipLiveAuthorityRunScopedApi(m.routeRunId)}
        outcomeHeading={m.manifestId ? "Governance decision" : "Review posture"}
        reviewOutcome={m.manifestId ? governanceOutcomeLine : reviewStatusSummary.reviewOutcome}
        highestUnresolvedSeverity={reviewStatusSummary.highestUnresolvedSeverity}
        findingsSummaryLine={findingsSummaryLine}
        evidenceCoverageLine={p.evidenceCoverageSummary.summaryLine}
        primaryConcern={reviewStatusSummary.primaryConcern}
        materialSeverityLine={materialSeverityLine}
        hasFindingsSnapshot={hasFindingsSnapshot}
        suppressedReason={decisionSnapshotSuppressedReason}
      />
      {executiveBottomLineEl}
      <RunDetailOverviewPanelClientDeferred
        runId={m.resolvedDetail.run.runId}
        architectureTitle={architectureSummaryTitle}
        architectureText={submittedArchitectureText}
        evidenceCount={evidenceInventoryCount}
        hasSubmittedArchitecture={hasSubmittedArchitecture}
        userAssertions={null}
        recommendedActions={recommendedActions}
        criticalCount={severityCounts.critical}
        highCount={severityCounts.high}
        pipelineIncomplete={!showDetailedOutcomeCards}
        proofStatusSlot={
          <RunDetailFirstScreenProofStatusClientDeferred
            key="run-detail-overview-proof-status"
            runId={m.resolvedDetail.run.runId}
            legacyRunStatus={m.resolvedDetail.run.legacyRunStatus ?? null}
            isDeadLettered={m.resolvedDetail.run.isDeadLettered === true}
            assertedTrailEmpty={assertedTrailEmpty}
          />
        }
      />
      {showDetailedOutcomeCards ? (
        <RunDetailDetailedOutcomeCardsDisclosure>
          {outcomeCardsEl}
        </RunDetailDetailedOutcomeCardsDisclosure>
      ) : null}
      <Suspense fallback={<RunDetailMidDeferredSkeleton />}>
        <RunDetailMidDeferredSections context={deferredContext} />
      </Suspense>
      {shouldShowOverviewDemotedSponsorReportCta(buyerFinalizedPackage, m.runCompleted) ? (
        <RunDetailSponsorReportCtaCardDeferred
          runId={m.resolvedDetail.run.runId}
          manifestId={m.manifestId}
          demoted
        />
      ) : null}
    </div>
  );
}
