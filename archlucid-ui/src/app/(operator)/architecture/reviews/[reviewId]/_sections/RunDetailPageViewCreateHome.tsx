import { Suspense } from "react";

import type { RunDetailLastFailureSummary } from "@/components/resolve-run-detail-last-failure-summary";
import { resolveReviewFailureRecordedAtUtc } from "@/components/resolve-run-detail-last-failure-summary";
import type { ReviewPipelineDiagnosticContext } from "@/lib/review-pipeline-stall-diagnosis";
import type { RunSummary } from "@/types/authority";

import {
  RunDetailActivitySourcesPanelDeferred,
  RunDetailArchitectureCreateWorkItemSectionDeferred,
  RunDetailArchitectureCreatedWorkspaceDeferred,
  RunDetailArchitectureSponsorSharingPanelDeferred,
  RunDetailCreateHomeActivityPanelDeferred,
  RunDetailCreateHomeEvidencePanelDeferred,
  RunDetailGovernanceDecisionSectionDeferred,
  RunDetailReviewPackageDoThisNextResolvedDeferred,
  RunDetailSubmittedArchitectureSectionDeferred,
} from "./run-detail-page-view-deferred-chunks";
import { RunDetailWorkspaceDisclosureControls } from "./RunDetailWorkspaceShell";
import { RunDetailMidDeferredSections } from "./RunDetailMidDeferredSections";
import { RunDetailExplanationSkeleton, RunDetailMidDeferredSkeleton } from "./RunDetailDeferredSkeleton";
import { RunDetailExplanationDeferred } from "./RunDetailExplanationDeferred";
import { RunDetailCreateHomeFindingsPanel } from "./RunDetailCreateHomeFindingsPanel";
import type { RunDetailPageModel } from "./run-detail-page-model";
import type { RunDetailPresentation } from "./run-detail-page-presentation";
import { readJudgeCapReductionFromFindingsSnapshot, readJudgeSkippedByCapFromFindingsSnapshot } from "@/lib/findings/read-judge-skipped-by-cap";
import { resolveFindingsSnapshotInsightDensityView } from "@/lib/findings/findings-snapshot-insight-density";
import { selectScopedEvidenceContradictionReviews } from "@/lib/findings/select-scoped-evidence-contradiction-reviews";
import {
  readHeldCheckLedgerFromFindingsSnapshot,
  readHeldCheckSecondPassFromFindingsSnapshot,
} from "@/lib/findings/read-held-check-ledger-from-findings-snapshot";
import { readProseAssumptionHeldCheckAsksFromFindingsSnapshot } from "@/lib/findings/read-prose-assumption-held-check-asks-from-findings-snapshot";
import { readProseAssumptionRegisterFromFindingsSnapshot } from "@/lib/findings/read-prose-assumption-register-from-findings-snapshot";
import { readPixelDiagramNotVerifiableSourcesFromContextSnapshot } from "@/lib/architecture-spine/read-pixel-diagram-not-verifiable-sources";
import { resolveArchitectureTabCanEditSource } from "@/lib/architecture/architecture-draft-spawn-one-writer";
import { hasAzureInventoryZipEvidence } from "@/lib/first-review/azure-inventory-zip-first-review-prompt";

export type RunDetailPageViewCreateHomeProps = {
  readonly model: RunDetailPageModel;
  readonly presentation: RunDetailPresentation;
  readonly createHomeActivityOutcomeCardsEl: React.JSX.Element;
  readonly reviewPackageDoThisNextEvidenceProps: {
    readonly evidenceCoverageLinkedCount: number | null;
    readonly evidenceCoverageTotalCount: number;
    readonly governanceDecisionRecorded: boolean;
    readonly pipelineDiagnosticContext: ReviewPipelineDiagnosticContext | null;
    readonly lastFailureSummary: RunDetailLastFailureSummary | null;
    readonly pipelineSummary: RunSummary;
    readonly runCompletedUtc: string | null;
    readonly intakeDescription: string | null;
    readonly intakeSystemName: string | null;
    readonly realModeFellBackToSimulator: boolean;
  };
};

/** Create-home workspace main column for architecture-created review detail. */
export function RunDetailPageViewCreateHome(props: RunDetailPageViewCreateHomeProps): React.JSX.Element {
  const { model: m, presentation, createHomeActivityOutcomeCardsEl, reviewPackageDoThisNextEvidenceProps } = props;
  const scopedEvidenceContradictionReviews = selectScopedEvidenceContradictionReviews(
    resolveFindingsSnapshotInsightDensityView(m.resolvedDetail).checklistCoverage,
  );
  const {
    architectureCreatedBaseline,
    architectureCreatedHomeModel,
    architectureEditHref,
    blockingApprovalCount,
    commitBlockedReason,
    createHomeActivityProvenanceAsOfLabel,
    createHomeActivityStatusLine,
    createHomeAnalysisStagesComplete,
    createHomePreFinalizeReadyToFinalize,
    deferredContext,
    evidenceCoverageSummary,
    evidenceInventoryItems,
    findingsCiteEvidenceWithoutSourceNames,
    hasFindingsSnapshot,
    evidenceReviewDateLabel,
    findingCoverageSummary,
    findingsTriageVisibleCount,
    finalizeReadinessEnabled,
    finalizeReadinessBlocks,
    quickDecisionFindings,
    requestAssumptionTexts,
    reviewDisplayTitle,
    reviewStatusSummary,
    submittedArchitectureText,
  } = presentation;
  const judgeCapReduction = readJudgeCapReductionFromFindingsSnapshot(m.resolvedDetail.findingsSnapshot);

  return (
    <>
      <RunDetailReviewPackageDoThisNextResolvedDeferred
        runId={m.resolvedDetail.run.runId}
        manifestId={m.manifestId}
        hasCommitBlockingFailures={findingCoverageSummary?.hasCommitBlockingFailures === true}
        blockingFindingCount={blockingApprovalCount}
        buyerPolishedArtifactTable={m.buyerPolishedArtifactTable}
        operatorGovernanceDecision={m.resolvedDetail.run.operatorGovernanceDecision}
        manifestStatus={m.manifestSummary?.status ?? null}
        runCompleted={m.runCompleted}
        nextAction={reviewStatusSummary.nextAction}
        showProgressTracker={m.showProgressTracker}
        legacyRunStatus={m.resolvedDetail.run.legacyRunStatus ?? null}
        isDeadLettered={m.resolvedDetail.run.isDeadLettered === true}
        openClarificationGapCount={
          architectureCreatedHomeModel === null
            ? null
            : architectureCreatedHomeModel.clarificationGaps.length
        }
        correctionHref={architectureEditHref}
        useCreateHomeWorkspaceTabs
        hasGoldenManifest={Boolean(m.manifestId)}
        commitBlockedReason={commitBlockedReason}
        serverFinalizeReadinessBlocks={finalizeReadinessBlocks}
        finalizeReadinessEnabled={finalizeReadinessEnabled}
        quickDecisionFindings={quickDecisionFindings}
        requestAssumptionTexts={requestAssumptionTexts}
        transparencyTrail={
          m.manifestSummary?.feasibilityVerdict?.transparencyTrail ??
          m.manifestSummaryForUi?.feasibilityVerdict?.transparencyTrail ??
          null
        }
        feasibilityVerdict={
          m.manifestSummary?.feasibilityVerdict ??
          m.manifestSummaryForUi?.feasibilityVerdict ??
          null
        }
        graphSnapshot={m.resolvedDetail.graphSnapshot}
        analysisStagesComplete={createHomeAnalysisStagesComplete}
        enginesSucceeded={findingCoverageSummary?.enginesSucceeded ?? null}
        judgeSkippedByCap={readJudgeSkippedByCapFromFindingsSnapshot(m.resolvedDetail.findingsSnapshot)}
        judgeConfiguredCap={judgeCapReduction?.configuredCap ?? null}
        judgeEffectiveCap={judgeCapReduction?.effectiveCap ?? null}
        heldCheckLedgerEntries={readHeldCheckLedgerFromFindingsSnapshot(m.resolvedDetail.findingsSnapshot)}
        heldCheckSecondPass={readHeldCheckSecondPassFromFindingsSnapshot(m.resolvedDetail.findingsSnapshot)}
        proseAssumptionRegisterEntries={readProseAssumptionRegisterFromFindingsSnapshot(m.resolvedDetail.findingsSnapshot)}
        proseAssumptionHeldCheckAsks={readProseAssumptionHeldCheckAsksFromFindingsSnapshot(m.resolvedDetail.findingsSnapshot)}
        pixelDiagramNotVerifiableSources={readPixelDiagramNotVerifiableSourcesFromContextSnapshot(m.resolvedDetail.contextSnapshot)}
        architectureRequestId={m.resolvedDetail.run.architectureRequestId}
        azureInventoryEvidencePresent={hasAzureInventoryZipEvidence(evidenceInventoryItems)}
        structuralExecutionMode={m.resolvedDetail.run.structuralExecutionMode}
        degradedFindingCoverage={m.resolvedDetail.degradedFindingCoverage === true}
        degradedFindingCoverageFailedEngineLabels={findingCoverageSummary?.failedEngineLabels ?? []}
        {...reviewPackageDoThisNextEvidenceProps}
      />
      <RunDetailWorkspaceDisclosureControls />
      <Suspense fallback={<RunDetailExplanationSkeleton />}>
        <RunDetailArchitectureCreatedWorkspaceDeferred
          baseline={architectureCreatedBaseline}
          architectureSourceText={submittedArchitectureText ?? ""}
          canEditDiagram={!m.manifestId}
          findings={quickDecisionFindings}
          scopedEvidenceContradictionReviews={scopedEvidenceContradictionReviews}
          evidenceGraphSnapshotId={m.resolvedDetail.run.graphSnapshotId ?? null}
          findingsTriageVisibleCount={findingsTriageVisibleCount}
          correctionHref={architectureEditHref}
          pagePrimaryOwnedElsewhere
          analysisStagesComplete={createHomeAnalysisStagesComplete}
          panels={{
            findings: (
              <RunDetailCreateHomeFindingsPanel
                runId={m.resolvedDetail.run.runId}
                packageCommitted={Boolean(m.manifestId)}
                buyerPolished={m.buyerPolishedArtifactTable ?? false}
              >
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
                  packageCommitted={Boolean(m.manifestId)}
                  manifestIdForExportGuard={m.manifestId}
                  analysisStagesComplete={createHomeAnalysisStagesComplete}
                  triageVisibleCount={findingsTriageVisibleCount}
                  requestAssumptionTexts={requestAssumptionTexts}
                  providerNeutralWorkItems={Boolean(m.manifestId)}
                  architectureWorkItemContext={
                    m.manifestId
                      ? {
                          architectureName: architectureCreatedBaseline.architectureName,
                          architectureOverview: architectureCreatedBaseline.architectureOverview,
                          ownerLabel: architectureCreatedBaseline.ownerLabel,
                        }
                      : null
                  }
                />
              </RunDetailCreateHomeFindingsPanel>
            ),
            evidence: (
              <RunDetailCreateHomeEvidencePanelDeferred
                packageName={reviewDisplayTitle}
                reviewDateLabel={evidenceReviewDateLabel}
                deliverableCount={m.artifacts.length}
                evidenceCoverageSummaryLine={evidenceCoverageSummary.summaryLine}
                linkedFindingCount={evidenceCoverageSummary.linkedCount}
                openFindingCount={evidenceCoverageSummary.totalCount}
                items={evidenceInventoryItems}
                findingsCiteEvidenceWithoutSourceNames={findingsCiteEvidenceWithoutSourceNames}
                findingsSnapshotStored={hasFindingsSnapshot === true}
                artifacts={m.artifacts}
                runId={m.resolvedDetail.run.runId}
                buyerPolished={m.buyerPolishedArtifactTable ?? false}
                hasGraphSnapshot={m.resolvedDetail.run.hasGraphSnapshot}
              />
            ),
            governance: (
              <>
                <RunDetailGovernanceDecisionSectionDeferred
                  runId={m.resolvedDetail.run.runId}
                  manifestId={m.manifestId}
                  buyerPolishedArtifactTable={m.buyerPolishedArtifactTable}
                  operatorGovernanceDecision={m.resolvedDetail.run.operatorGovernanceDecision}
                  operatorGovernanceDecisionRationale={m.resolvedDetail.run.operatorGovernanceDecisionRationale}
                  operatorGovernanceDecisionUtc={m.resolvedDetail.run.operatorGovernanceDecisionUtc}
                  operatorGovernanceDecisionByUserId={m.resolvedDetail.run.operatorGovernanceDecisionByUserId}
                  manifestStatus={m.manifestSummary?.status ?? null}
                  governanceGateLabel={m.governanceGateLabel}
                  governanceGateOperatorLabel={m.governanceGateOperatorLabel}
                  blockingFindingCount={blockingApprovalCount}
                  manifestUnresolvedIssueCount={m.manifestSummary?.unresolvedIssueCount ?? null}
                  hasGovernanceWarnings={m.resolvedDetail.run.hasGovernanceWarnings}
                  pagePrimaryOwnedElsewhere
                />
                {m.manifestId ? (
                  <>
                    <RunDetailArchitectureCreateWorkItemSectionDeferred
                      runId={m.resolvedDetail.run.runId}
                      architectureName={architectureCreatedBaseline.architectureName}
                      architectureOverview={architectureCreatedBaseline.architectureOverview}
                      ownerLabel={architectureCreatedBaseline.ownerLabel}
                      findings={quickDecisionFindings}
                    />
                    <RunDetailArchitectureSponsorSharingPanelDeferred
                      runId={m.resolvedDetail.run.runId}
                      manifestVersion={m.manifestId}
                      architecture={architectureCreatedBaseline}
                      architectureSourceText={submittedArchitectureText ?? ""}
                      findings={quickDecisionFindings}
                      pagePrimaryOwnedElsewhere
                    />
                  </>
                ) : null}
              </>
            ),
            activity: (
              <RunDetailCreateHomeActivityPanelDeferred
                runId={m.resolvedDetail.run.runId}
                routeRunId={m.routeRunId}
                manifestId={m.manifestId ?? null}
                showProgressTracker={m.showProgressTracker}
                statusLine={createHomeActivityStatusLine}
                provenanceAsOfLabel={createHomeActivityProvenanceAsOfLabel}
                preFinalizeReadyToFinalize={createHomePreFinalizeReadyToFinalize}
                progressForPipelineUi={m.progressForPipelineUi}
                loadedFindingsCount={quickDecisionFindings.length}
                pipelineDiagnosticContext={m.pipelineDiagnosticContext}
                outcomeCards={createHomeActivityOutcomeCardsEl}
                lastFailureSummary={reviewPackageDoThisNextEvidenceProps.lastFailureSummary}
                legacyRunStatus={m.resolvedDetail.run.legacyRunStatus ?? null}
                failureRecordedAtUtc={resolveReviewFailureRecordedAtUtc({
                  pipelineSummary: m.progressForPipelineUi,
                  runCompletedUtc: m.resolvedDetail.run.completedUtc ?? null,
                })}
                midDeferred={
                  <Suspense fallback={<RunDetailMidDeferredSkeleton />}>
                    <RunDetailMidDeferredSections context={deferredContext} includeSavingsSummary={false} />
                  </Suspense>
                }
                sourcesPanel={<RunDetailActivitySourcesPanelDeferred />}
                pagePrimaryOwnedElsewhere
              />
            ),
            submittedArchitecture: (
              <RunDetailSubmittedArchitectureSectionDeferred
                architectureText={submittedArchitectureText}
                canEditSource={resolveArchitectureTabCanEditSource(architectureEditHref)}
                editHref={architectureEditHref}
                useStructuredPresentation={false}
                runId={m.resolvedDetail.run.runId}
                manifestVersion={m.manifestId}
                sectionTitle="Submitted brief"
              />
            ),
          }}
        />
      </Suspense>
    </>
  );
}
