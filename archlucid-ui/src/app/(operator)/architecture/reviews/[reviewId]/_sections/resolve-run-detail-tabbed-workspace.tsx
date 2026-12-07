import Link from "next/link";
import { Suspense } from "react";

import { cn } from "@/lib/utils";
import { OPERATOR_LAYOUT, OPERATOR_LINK, OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { deriveReviewDetailTabActivityAt } from "@/lib/review-detail-tab-activity";
import { resolveReviewWorkspaceLifecycle } from "@/lib/resolve-review-workspace-lifecycle";
import { RunDetailActivityTabSectionNav } from "@/components/runs/RunDetailActivityTabSectionNav";
import { resolveRunDetailLastFailureSummary } from "@/components/resolve-run-detail-last-failure-summary";
import { ReviewInPipelineBanner } from "@/components/reviews/ReviewInPipelineBanner";
import { RunDetailInFlightDeskChrome } from "@/components/reviews/RunDetailInFlightDeskChrome";
import { ReviewDefensibilityStrip } from "@/components/reviews/ReviewDefensibilityStrip";
import { reviewPipelineDiagnosticContextFromRunDetail } from "@/lib/review-pipeline-diagnostic-context";
import { buildReviewDefensibilityStripProps } from "@/lib/reviews/build-review-defensibility-strip-props";
import {
  resolveRunDetailDeferredSurfaceFindingCount,
  resolveRunDetailFindingsTabBadgeCount,
  resolveRunDetailFindingsTabCountHonestyLabel,
} from "@/lib/runs/run-detail-findings-tab-badge-count";
import { RunDetailInfeasibleDecisionLead } from "./RunDetailInfeasibleDecisionLead";
import { composeRunDetailTabbedWorkspaceEvidenceShell } from "./RunDetailTabbedWorkspaceEvidenceShell";
import { composeRunDetailTabbedWorkspaceGovernanceShell } from "./RunDetailTabbedWorkspaceGovernanceShell";
import { composeRunDetailTabbedWorkspaceOverviewShell } from "./RunDetailTabbedWorkspaceOverviewShell";
import { composeRunDetailActivityTab } from "./RunDetailActivityTabComposition";
import type { RunDetailPresentation } from "./run-detail-page-presentation";
import { resolveArchitectureTabCanEditSource } from "@/lib/architecture/architecture-draft-spawn-one-writer";

import type { RunDetailPageModel } from "./run-detail-page-model";
import { resolveReviewPackagePipelineInFlight } from "./resolve-review-package-pipeline-in-flight";
import { resolveReviewPackagePrimaryAction } from "./resolve-review-package-primary-action";
import { resolveRunDetailActionsSystemNameLabel } from "@/lib/run-detail-workspace-derive";
import {
  RecurrenceSchedulePostCommitCardDeferred,
  RunDetailArchitectureGraphIsland,
  RunDetailBelowFoldDeferredSkeleton,
  RunDetailBelowFoldSectionsDeferred,
  RunDetailExplanationConfidenceBannerDeferred,
  RunDetailExplanationDeferred,
  RunDetailGenerateAdrFromRunModal,
  RunDetailHolisticCriticPanelDeferred,
  RunDetailLastFailureCardDeferred,
  RunDetailManifestSummaryAlertsDeferred,
  RunDetailManifestSummarySectionDeferred,
  RunDetailOperatorTechnicalForensicsPanelDeferred,
  RunDetailPackageChangesSinceFinalizeSection,
  RunDetailPackageChangesSinceFinalizeSkeleton,
  RunDetailPolicyPackImpactCalloutDeferred,
  RunDetailPostCommitHabitIsland,
  RunDetailProgressTrackerDeferred,
  RunDetailReviewPackageSectionDeferred,
  RunDetailReviewPackageShareRowDeferred,
  RunDetailReviewPackageSponsorHandoffGateDeferred,
  RunDetailRunActionsSectionDeferred,
  RunDetailSampleReviewPackageSummaryDeferred,
  RunDetailSubmittedArchitectureSectionDeferred,
  RunDetailTechnologyBaselineSection,
  resolveRunDetailSponsorBriefingSection,
} from "./RunDetailTabbedWorkspaceDeferredImports";

export type RunDetailTabbedWorkspaceResolved = {
  readonly inPipelineBannerEl: React.JSX.Element | null;
  readonly defensibilityStripEl: React.JSX.Element | null;
  readonly lifecycle: ReturnType<typeof resolveReviewWorkspaceLifecycle>;
  readonly tabActivityAt: ReturnType<typeof deriveReviewDetailTabActivityAt>;
  readonly tabCounts: {
    readonly findings: number | null;
    readonly findingsHonestyLabel: string | null;
    readonly evidence: number | null;
    readonly decisionsRemediation: number | null;
  };
  readonly panels: {
    readonly overview: React.JSX.Element;
    readonly findings: React.JSX.Element;
    readonly evidence: React.JSX.Element;
    readonly policies: React.JSX.Element;
    readonly decisionsRemediation: React.JSX.Element;
    readonly reviewPackage: React.JSX.Element;
    readonly architecture: React.JSX.Element;
    readonly activity: React.JSX.Element;
  };
};

/** Resolves tab panels and workspace chrome props for the tabbed run-detail workspace. */
export function resolveRunDetailTabbedWorkspace(
  model: RunDetailPageModel,
  presentation: RunDetailPresentation,
): RunDetailTabbedWorkspaceResolved | null {
  const m = model;
  const p = presentation;
  const {
    architectureEditHref,
    architectureTabSubmittedHelperText,
    blockingApprovalCount,
    deferredContext,
    evidenceInventoryCount,
    findingCoverageSummary,
    pendingDecisionCount,
    quickDecisionFindings,
    reviewPolicyPackCallout,
    reviewStatusSummary,
    showArchitectureCreatedHome,
    showDemoMarketingChrome,
    submittedArchitectureText,
    requestAssumptionTexts,
    lowExtractionConfidenceCount,
  } = p;

  if (showArchitectureCreatedHome) {
    return null;
  }

  const deferredSurfaceFindingCount = resolveRunDetailDeferredSurfaceFindingCount(
    m.findingCountDisplay,
    quickDecisionFindings,
  );

  const overviewPanelEl = composeRunDetailTabbedWorkspaceOverviewShell({ model: m, presentation: p });
  const evidenceTabPanelEl = composeRunDetailTabbedWorkspaceEvidenceShell({ model: m, presentation: p });
  const governanceTabPanelEl = composeRunDetailTabbedWorkspaceGovernanceShell({ model: m, presentation: p });

  const explanationDeferredEl = (
    <RunDetailExplanationDeferred
      runId={m.routeRunId}
      buyerPolishedArtifactTable={m.buyerPolishedArtifactTable}
      resolvedDetail={m.resolvedDetail}
      explanationSummary={m.explanationSummary}
      explanationFailure={m.explanationFailure}
      findingCountDisplay={m.findingCountDisplay}
      warningCountDisplay={m.warningCountDisplay}
      goldenManifestJsonForExport={m.goldenManifestJsonForExport}
      manifestRuleSetId={m.manifestSummaryForUi?.ruleSetId ?? null}
      manifestRuleSetVersion={m.manifestSummaryForUi?.ruleSetVersion ?? null}
      requestAssumptionTexts={requestAssumptionTexts}
    />
  );
  const submittedArchitectureTabEl = (
    <RunDetailSubmittedArchitectureSectionDeferred
      architectureText={submittedArchitectureText}
      canEditSource={resolveArchitectureTabCanEditSource(architectureEditHref)}
      editHref={architectureEditHref}
      useStructuredPresentation
      runId={m.resolvedDetail.run.runId}
      manifestVersion={m.manifestId}
      helperText={architectureTabSubmittedHelperText}
    />
  );
  const architectureTabPanelEl = (
    <div className="space-y-4">
      {submittedArchitectureTabEl}
      <RunDetailTechnologyBaselineSection
        runId={m.resolvedDetail.run.runId}
        manifestFinalized={Boolean(m.manifestId)}
        buyerPolished={m.buyerPolishedArtifactTable ?? false}
        usedStaticDemoRun={m.usedStaticDemoRun}
        warningCountDisplay={m.warningCountDisplay}
      />
      <RunDetailArchitectureGraphIsland model={m} context={deferredContext} />
    </div>
  );

  const reviewPackageSponsorHandoffVisible =
    m.manifestId
      ? resolveReviewPackagePrimaryAction({
          runId: m.resolvedDetail.run.runId,
          manifestId: m.manifestId,
          hasCommitBlockingFailures: findingCoverageSummary?.hasCommitBlockingFailures === true,
          blockingFindingCount: blockingApprovalCount,
          buyerPolishedArtifactTable: m.buyerPolishedArtifactTable,
          operatorGovernanceDecision: m.resolvedDetail.run.operatorGovernanceDecision,
          manifestStatus: m.manifestSummary?.status ?? null,
          runCompleted: m.runCompleted,
          nextAction: reviewStatusSummary.nextAction,
        }).kind === "send-to-sponsor"
      : false;

  const sampleReviewPackageSummaryEl =
    m.usedStaticDemoRun ? (
      <RunDetailSampleReviewPackageSummaryDeferred
        runId={m.resolvedDetail.run.runId}
        manifestId={m.manifestId}
        artifactCount={m.artifacts.length}
        findingCount={deferredSurfaceFindingCount}
      />
    ) : null;

  const inPipelineBannerEl = m.showProgressTracker ? (
    <RunDetailInFlightDeskChrome
      runId={m.resolvedDetail.run.runId}
      architectureId={m.resolvedDetail.run.architectureId ?? null}
      pipelineBanner={
        <ReviewInPipelineBanner
          runId={m.resolvedDetail.run.runId}
          initialSummary={m.progressForPipelineUi}
          diagnosticContext={reviewPipelineDiagnosticContextFromRunDetail(m.resolvedDetail.run)}
        />
      }
    />
  ) : null;

  const pipelineInFlight = resolveReviewPackagePipelineInFlight(m.showProgressTracker);
  const defensibilityStripProps = buildReviewDefensibilityStripProps(
    m.manifestSummaryForUi?.feasibilityVerdict ?? m.manifestSummary?.feasibilityVerdict,
    {
      pipelineInFlight,
      // No persisted critic-inclusion field on the summary DTO — do not infer "Included" from the progress tracker.
      criticAbsent: true,
    },
  );
  const defensibilityStripEl =
    defensibilityStripProps !== null ? <ReviewDefensibilityStrip {...defensibilityStripProps} /> : null;

  return {
    inPipelineBannerEl,
    defensibilityStripEl,
    lifecycle: resolveReviewWorkspaceLifecycle({
      manifestId: m.manifestId,
      showProgressTracker: m.showProgressTracker,
      runCompleted: m.runCompleted,
    }),
    tabActivityAt: deriveReviewDetailTabActivityAt({
      run: m.resolvedDetail.run,
      manifestSummary: m.manifestSummary,
      manifestId: m.manifestId,
      findings: quickDecisionFindings,
      operatorGovernanceDecisionUtc: m.resolvedDetail.run.operatorGovernanceDecisionUtc,
    }),
    tabCounts: {
      findings: resolveRunDetailFindingsTabBadgeCount(m.findingCountDisplay, quickDecisionFindings),
      findingsHonestyLabel: resolveRunDetailFindingsTabCountHonestyLabel(
        m.findingCountDisplay,
        quickDecisionFindings,
      ),
      evidence: evidenceInventoryCount >= 0 ? evidenceInventoryCount : null,
      decisionsRemediation: pendingDecisionCount > 0 ? pendingDecisionCount : null,
    },
    panels: {
      overview: overviewPanelEl,
      findings: (
        <>
          {m.explanationSummary !== null ? (
            <RunDetailExplanationConfidenceBannerDeferred summary={m.explanationSummary} />
          ) : null}
          {explanationDeferredEl}
          <RunDetailHolisticCriticPanelDeferred
            runId={m.resolvedDetail.run.runId}
            hasGoldenManifest={Boolean(m.manifestId)}
          />
        </>
      ),
      evidence: evidenceTabPanelEl,
      policies: (
        <div className="space-y-4">
          {reviewPolicyPackCallout !== null ? (
            <RunDetailPolicyPackImpactCalloutDeferred
              ruleSetId={reviewPolicyPackCallout.ruleSetId}
              ruleSetVersion={reviewPolicyPackCallout.ruleSetVersion}
              runId={m.resolvedDetail.run.runId}
              totalFindingCount={deferredSurfaceFindingCount}
              architectureRequestId={m.resolvedDetail.run.architectureRequestId}
              effectiveGovernanceAtCommit={reviewPolicyPackCallout.effectiveGovernanceAtCommit}
            />
          ) : null}
          {!m.manifestId ? (
            <p className={cn("m-0 text-neutral-600 dark:text-neutral-400", OPERATOR_TYPOGRAPHY.body)} data-testid="run-detail-policies-unfinalized">
              Policy results will appear here after the review is analyzed and finalized.
            </p>
          ) : null}
          {m.manifestId && m.manifestSummaryForUi ? (
            <RunDetailManifestSummarySectionDeferred
              manifestSummary={m.manifestSummaryForUi}
              buyerPolishedShell={m.buyerPolishedArtifactTable}
              runExecution={{
                realModeFellBackToSimulator: m.resolvedDetail.run.realModeFellBackToSimulator,
                pilotAoaiDeploymentSnapshot: m.resolvedDetail.run.pilotAoaiDeploymentSnapshot ?? null,
              }}
              careerArtifactHonesty={{
                progressSummary: m.progressForPipelineUi,
                manifestSummary: m.manifestSummaryForUi,
                graphSnapshot: m.resolvedDetail.graphSnapshot,
                enginesSucceeded: findingCoverageSummary?.enginesSucceeded ?? null,
                isSample: m.usedStaticDemoRun,
              }}
            />
          ) : null}
          <RunDetailManifestSummaryAlertsDeferred
            manifestSummaryFailure={m.manifestSummaryFailure}
            manifestSummaryMalformed={m.manifestSummaryMalformed}
          />
        </div>
      ),
      decisionsRemediation: governanceTabPanelEl,
      reviewPackage: (
        <div className="space-y-4">
          <RunDetailInfeasibleDecisionLead
            feasibilityVerdict={m.manifestSummaryForUi?.feasibilityVerdict ?? m.manifestSummary?.feasibilityVerdict ?? null}
            runId={m.resolvedDetail.run.runId}
          />
          {m.manifestId ? (
            <RunDetailReviewPackageSponsorHandoffGateDeferred
              runId={m.resolvedDetail.run.runId}
              manifestId={m.manifestId}
              hasCommitBlockingFailures={findingCoverageSummary?.hasCommitBlockingFailures === true}
              blockingFindingCount={blockingApprovalCount}
              buyerPolishedArtifactTable={m.buyerPolishedArtifactTable}
              operatorGovernanceDecision={m.resolvedDetail.run.operatorGovernanceDecision}
              manifestStatus={m.manifestSummary?.status ?? null}
              runCompleted={m.runCompleted}
              nextAction={reviewStatusSummary.nextAction}
              showSponsorHandoff={reviewPackageSponsorHandoffVisible}
              goldenManifestJsonForExport={m.goldenManifestJsonForExport}
              manifestSummary={m.manifestSummaryForUi ?? m.manifestSummary}
              trustEvidenceCard={m.resolvedDetail.trustEvidenceCard}
              usedStaticDemoRun={m.usedStaticDemoRun}
              showExtendedSponsorBriefing={m.showPilotScorecardPackageCta}
              lowExtractionConfidenceCount={lowExtractionConfidenceCount}
              enginesSucceeded={findingCoverageSummary?.enginesSucceeded ?? null}
              progressSummary={m.resolvedDetail.run}
              graphSnapshot={m.resolvedDetail.graphSnapshot}
              findingsSnapshot={m.resolvedDetail.findingsSnapshot}
            />
          ) : null}
          <RunDetailReviewPackageSectionDeferred
            manifestId={m.manifestId}
            runId={m.resolvedDetail.run.runId}
            artifactCount={
              m.artifactsFailure !== null || m.artifactsMalformed !== null ? null : m.artifacts.length
            }
            findingCount={deferredSurfaceFindingCount}
            storedDecisionCount={m.manifestSummaryForUi?.decisionCount ?? m.manifestSummary?.decisionCount ?? null}
            showExportActions={Boolean(m.manifestId) && !m.usedStaticDemoRun}
          />
          {m.manifestId ? (
            <RunDetailReviewPackageShareRowDeferred
              runId={m.resolvedDetail.run.runId}
              manifestId={m.manifestId}
              completedUtc={m.resolvedDetail.run.completedUtc}
            />
          ) : null}
          {m.manifestId ? (
            <Suspense fallback={<RunDetailPackageChangesSinceFinalizeSkeleton />}>
              <RunDetailPackageChangesSinceFinalizeSection
                context={deferredContext}
                finalizeUtc={
                  m.manifestSummaryForUi?.createdUtc?.trim() ||
                  m.manifestSummary?.createdUtc?.trim() ||
                  null
                }
              />
            </Suspense>
          ) : null}
          {showDemoMarketingChrome ? sampleReviewPackageSummaryEl : null}
          {!m.buyerPolishedArtifactTable ? (
            <div className={cn("flex flex-wrap items-center", OPERATOR_LAYOUT.inlineGap)}>
              <RunDetailGenerateAdrFromRunModal
                input={m.adrGeneratorInput}
                totalFindingCount={m.careerExportEligibleFindingCount}
                enginesSucceeded={findingCoverageSummary?.enginesSucceeded ?? null}
                graphSnapshot={m.resolvedDetail.graphSnapshot}
                progressSummary={m.progressForPipelineUi}
                findingsSnapshot={m.resolvedDetail.findingsSnapshot}
                buyerPolished={false}
              />
            </div>
          ) : null}
          {resolveRunDetailSponsorBriefingSection(m, {
            pagePrimaryOwnedElsewhere: true,
            enginesSucceeded: findingCoverageSummary?.enginesSucceeded ?? null,
            manifestSummary: m.manifestSummaryForUi ?? m.manifestSummary,
            progressSummary: m.progressForPipelineUi,
            graphSnapshot: m.resolvedDetail.graphSnapshot,
            structuralExecutionMode: m.resolvedDetail.run.structuralExecutionMode,
            workingCareerRehearsalDoor: m.progressForPipelineUi.workingCareerRehearsalDoor,
          })}
          {m.manifestId ? (
            <RunDetailPostCommitHabitIsland model={m} context={deferredContext} />
          ) : null}
          {m.manifestId ? (
            <RecurrenceSchedulePostCommitCardDeferred
              runId={m.routeRunId}
              architectureId={m.resolvedDetail.run.architectureId ?? null}
              architectureDisplayName={m.headline}
              hasStickinessPrompt={Boolean(m.manifestId)}
              pagePrimaryOwnedElsewhere
            />
          ) : null}
          {!m.buyerPolishedArtifactTable ? (
            <RunDetailRunActionsSectionDeferred
              runId={m.resolvedDetail.run.runId}
              systemName={resolveRunDetailActionsSystemNameLabel(m.resolvedDetail.run, m.headline)}
              manifestId={m.manifestId}
              hasCommitBlockingFailures={findingCoverageSummary?.hasCommitBlockingFailures === true}
              operatorGovernanceDecision={m.resolvedDetail.run.operatorGovernanceDecision ?? null}
              isArchived={m.resolvedDetail.run.isArchived === true}
              pipelineInFlight={resolveReviewPackagePipelineInFlight(m.showProgressTracker)}
            />
          ) : null}
        </div>
      ),
      architecture: architectureTabPanelEl,
      activity: composeRunDetailActivityTab({ model: m, deferredContext }),
    },
  };
}
