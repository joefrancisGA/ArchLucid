"use client";

import { useCallback, useEffect, useMemo, useState } from "react";
import { usePathname, useSearchParams } from "next/navigation";
import type { ReactElement } from "react";

import { ArchitectureCreatedFindingsEvidenceOrientationStrip } from "@/components/architecture/ArchitectureCreatedFindingsEvidenceOrientationStrip";
import { ActorDependentFindingsQuietEnginesHint } from "@/components/findings/ActorDependentFindingsQuietEnginesHint";
import { EngineInsightNoveltyRatesFootnote } from "@/components/findings/EngineInsightNoveltyRatesFootnote";
import { FindingsHiddenFilterHonestyBand } from "@/components/findings/FindingsHiddenFilterHonestyBand";
import { FindingsItsmExportToolbar } from "@/components/findings/FindingsItsmExportToolbar";
import type { WithheldFindingRow } from "@/lib/findings/findings-withheld-band";
import { FindingsWithheldBand } from "@/components/findings/FindingsWithheldBand";
import { FindingMergeConflictListCue } from "@/components/findings/FindingMergeConflictListCue";
import { RunDetailFindingsCardViewLazy } from "@/components/findings/RunDetailFindingsCardViewLazy";
import { RunDetailFindingsDenseTable } from "@/components/findings/RunDetailFindingsDenseTable";
import { RunDetailFindingsListViewToggle } from "@/components/findings/RunDetailFindingsListViewToggle";
import { FindingKeyboardTriageHost } from "@/components/governance/findings/FindingKeyboardTriageHost";
import { ReviewAssumptionConfirmationStrip } from "@/components/findings/ReviewAssumptionConfirmationStrip";
import { RootCauseClusterDispositionStrip } from "@/components/findings/RootCauseClusterDispositionStrip";
import { RunDetailFindingsHeaderPartialCaptureHonesty } from "@/components/findings/RunDetailFindingsHeaderPartialCaptureHonesty";
import {
  RunDetailFindingsToolbar,
  filterFindingsForToolbar,
  sortFindingsForToolbar,
  useRunDetailFindingsToolbarState,
  type RunDetailFindingsFilterKind} from "@/components/findings/RunDetailFindingsToolbar";
import type { FindingsNaturalLanguageFacets } from "@/lib/findings/findings-natural-language-filter";
import { applyFindingsConfidenceVisibility } from "@/lib/findings/finding-confidence-filter";
import {
  architectureAssessmentFindingsPresentation,
  reviewFindingsGovernanceQueuePresentation} from "@/lib/metric-count-presentation";
import { ReviewPackageGovernanceFindingsVocabularyRail } from "@/components/ReviewPackageGovernanceFindingsVocabularyRail";
import { CanonicalObjectSecondaryViewStrip } from "@/components/usability/CanonicalObjectSecondaryViewStrip";
import { SimulatorRunRehearsalCaption } from "@/components/usability/SimulatorRunRehearsalCaption";
import { WorkingCareerRehearsalChooser } from "@/components/governance/WorkingCareerRehearsalChooser";
import type { StructuralExecutionModeInput } from "@/lib/structural-execution-mode";
import { SelfDescribingMetricCount } from "@/components/usability/SelfDescribingMetricCount";
import { useProductLine } from "@/components/product-line/ProductLineProvider";
import { useWorkspaceMode } from "@/components/WorkspaceModeProvider";
import { buildCanonicalObjectSecondaryView } from "@/lib/canonical-object-home-registry";
import { useArchitectWorkspaceChrome } from "@/hooks/useArchitectWorkspaceChrome";
import {
  useReviewFindingsLastVisitPersist,
  useReviewFindingsLastVisitRestore} from "@/hooks/use-review-findings-last-visit";
import { useReviewFindingsVisibilityState } from "@/hooks/use-review-findings-visibility-state";
import { applyVerifyHypothesesJobViewSort } from "@/lib/findings/finding-job-view";
import { isFindingMergeConflictReviewFinding } from "@/lib/review-quality/finding-quality-signals";
import { deriveFindingsHiddenFilterHonesty } from "@/lib/findings/findings-hidden-filter-honesty";
import {
  filterReviewDetailFindingsHideGeneric,
  sortReviewDetailFindingsBySignal} from "@/lib/findings/review-detail-findings-density-sort";
import { INSIGHT_DENSITY_TYPED_ENGINE_HONESTY_LINE } from "@/lib/findings/insight-density-band";
import {
  countFindingsByClassificationBand,
  filterFindingsByClassificationBand,
  type ReviewFindingsClassificationBandId} from "@/lib/findings/review-detail-findings-classification-band";
import { COMMAND_PALETTE_FINDING_CHECKLIST_BAND_EVENT } from "@/lib/command-palette-handler-actions";
import { countActorNodesInGraphSnapshot } from "@/lib/graph-snapshot-actor-count";
import {
  deriveRunDetailFindingsTriageCounts,
  formatFindingsExcludedSummaryLine} from "@/lib/runs/run-detail-findings-triage-counts";
import {
  defaultReviewFindingsListView,
  parseReviewFindingsListViewFromSearch,
  REVIEW_FINDINGS_LIST_VIEW_PARAM,
} from "@/lib/findings/review-findings-list-view";
import { DEFAULT_REVIEW_FINDINGS_TOOLBAR_SORT } from "@/lib/findings/review-findings-toolbar-sort-url";
import {
  parseReviewFindingsClassificationBandFromSearch,
  reviewFindingsClassificationBandHrefFromSearch,
  REVIEW_FINDINGS_CLASSIFICATION_BAND_PARAM} from "@/lib/findings/review-findings-last-visit-url";
import {
  resolveFindingJobViewFromSearchParam,
  REVIEW_FINDINGS_JOB_VIEW_PARAM,
} from "@/lib/findings/review-findings-job-view-url";
import { commitHrefIfChanged } from "@/lib/navigation/replace-if-href-changed";
import { buildWorkspaceCardRenderedFindings } from "@/lib/quick-decision-finding-merge-and-sort";
import type { QuickDecisionFinding } from "@/lib/quick-decision-summary-derive";
import { formatRunDetailFindingsMissingFindingIdLine } from "@/lib/quick-decision-summary-derive";
import {
  BUYER_SUMMARY_AGENT_FINDINGS_OMISSION_LINE,
  formatFindingStreamDualCountLine,
} from "@/lib/finding-stream-product-of-record-copy";
import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { Tabs, TabsList, TabsTrigger } from "@/components/ui/tabs";
import { REVIEW_FINDINGS_LAST_VISIT_RESTORE_NOT_LOAD_FAILURE_LINE } from "@/lib/findings/review-findings-last-visit-restore-not-load-failure-copy";
import { AnalysisCoverageNotice } from "@/components/ui/analysis-coverage-notice";
import { canAssertScopedAbsence, type AnalysisCoverage } from "@/lib/analysis-coverage";
import { REVIEW_UNCITED_BAND_EMPTY_NOT_LOAD_FAILURE_LINE } from "@/lib/findings/review-uncited-band-empty-not-load-failure-copy";
import { GUIDED_REVIEW_FINDINGS_TOOLBAR_FILTER_EMPTY_NOT_LOAD_FAILURE_LINE } from "@/lib/findings/guided-review-findings-toolbar-filter-empty-not-load-failure-copy";
import { reviewFindingsLastVisitHasUrlParams } from "@/lib/findings/review-findings-last-visit-url";
import { runDetailFindingsToolbarFilterActive } from "@/lib/findings/run-detail-findings-toolbar-filter-active";
import { cn } from "@/lib/utils";

import { RunFindingVerificationMethods } from "./RunFindingVerificationMethods";

export type RunDetailFindingsWorkspaceProps = {
  readonly runId: string;
  readonly findings: readonly QuickDecisionFinding[];
  readonly buyerPolishedShell?: boolean;
  readonly headlineFindingCount?: number | null;
  readonly headlineWarningCount?: number | null;
  readonly usingExplanationFallback?: boolean;
  readonly manifestRuleSetId?: string | null;
  readonly manifestRuleSetVersion?: string | null;
  readonly providerNeutralWorkItems?: boolean;
  readonly architectureWorkItemContext?: {
    readonly architectureName: string;
    readonly architectureOverview: string;
    readonly ownerLabel: string | null;
  } | null;
  readonly analysisCoverage?: AnalysisCoverage | null;
  readonly packageCommitted?: boolean;
  readonly manifestIdForExportGuard?: string | null;
  readonly analysisStagesComplete?: boolean;
  readonly triageVisibleCount?: number;
  readonly graphSnapshot?: unknown;
  readonly requestAssumptionTexts?: readonly string[];
  readonly withheldFindings?: readonly WithheldFindingRow[];
  readonly withheldListLoadState?: string | null;
  readonly buyerSummaryOmitsAgentFindings?: boolean;
  readonly structuralExecutionMode?: StructuralExecutionModeInput;
  readonly onNavigateActivity?: () => void;
  readonly onNavigateClarifications?: () => void;
  readonly parentArchitectureId?: string | null;
  readonly findingsMissingFindingIdCount?: number;
};

/** Findings list with workspace toolbar filters for the review detail page. */
export function RunDetailFindingsWorkspace(props: RunDetailFindingsWorkspaceProps): ReactElement {
  const pathname = usePathname() ?? "";
  const searchParams = useSearchParams();
  const { isWorkingMode } = useWorkspaceMode();
  const { productLine } = useProductLine();
  const architectWorkspaceChrome = useArchitectWorkspaceChrome();
  const urlClassificationBand = parseReviewFindingsClassificationBandFromSearch(
    searchParams.get(REVIEW_FINDINGS_CLASSIFICATION_BAND_PARAM),
  );
  const urlListView =
    parseReviewFindingsListViewFromSearch(searchParams.get(REVIEW_FINDINGS_LIST_VIEW_PARAM))
    ?? defaultReviewFindingsListView(architectWorkspaceChrome);
  const parentArchitectureId = props.parentArchitectureId?.trim() ?? "";
  const workingInstrument =
    isWorkingMode && parentArchitectureId.length > 0
      ? { architectureId: parentArchitectureId, isWorkingMode: true as const }
      : undefined;
  const toolbar = useRunDetailFindingsToolbarState();
  const {
    showLowConfidence,
    showAdvisory,
    hideGenericLowDensity,
    setShowLowConfidence,
    setShowAdvisory,
    setHideGenericLowDensity,
  } = useReviewFindingsVisibilityState();

  useReviewFindingsLastVisitRestore({
    runId: props.runId,
    enabled: architectWorkspaceChrome});

  function applyNaturalLanguageFacets(facets: FindingsNaturalLanguageFacets): void {

    if (facets.severity !== null) {
      toolbar.setFilter(facets.severity as RunDetailFindingsFilterKind);
    } else if (facets.status === "open") {
      toolbar.setFilter("unresolved");
    } else if (facets.status === "disposed") {
      toolbar.setFilter("resolved");
    }

    toolbar.setSearchQuery(facets.titleKeywords.join(" "));
  }

  const [classificationBand, setClassificationBandState] = useState<ReviewFindingsClassificationBandId>(
    "decision-grade",
  );

  const setClassificationBand = useCallback(
    (next: ReviewFindingsClassificationBandId): void => {
      setClassificationBandState(next);

      if (pathname.length === 0) {
        return;
      }

      commitHrefIfChanged(
        reviewFindingsClassificationBandHrefFromSearch(searchParams.toString(), pathname, next),
        { notify: false },
      );
    },
    [pathname, searchParams],
  );

  useEffect(() => {
    const syncClassificationBandFromUrl = (): void => {
      setClassificationBandState((current) => {
        const next = parseReviewFindingsClassificationBandFromSearch(
          new URLSearchParams(window.location.search).get(REVIEW_FINDINGS_CLASSIFICATION_BAND_PARAM),
        );

        return current === next ? current : next;
      });
    };

    syncClassificationBandFromUrl();
    window.addEventListener("popstate", syncClassificationBandFromUrl);

    return () => {
      window.removeEventListener("popstate", syncClassificationBandFromUrl);
    };
  }, []);

  useEffect(() => {
    setClassificationBandState((current) => (current === urlClassificationBand ? current : urlClassificationBand));
  }, [urlClassificationBand]);

  const [listView, setListViewState] = useState(() => defaultReviewFindingsListView(architectWorkspaceChrome));

  useEffect(() => {
    // Next.js client navigations update useSearchParams before window.location.search catches up.
    setClassificationBandState(urlClassificationBand);
    setListViewState(urlListView);
  }, [architectWorkspaceChrome, props.runId, urlClassificationBand, urlListView]);

  useEffect(() => {
    const syncListViewFromUrl = (): void => {
      setListViewState((current) => {
        const next =
          parseReviewFindingsListViewFromSearch(
            new URLSearchParams(window.location.search).get(REVIEW_FINDINGS_LIST_VIEW_PARAM),
          ) ?? defaultReviewFindingsListView(architectWorkspaceChrome);

        return current === next ? current : next;
      });
    };

    syncListViewFromUrl();
    window.addEventListener("popstate", syncListViewFromUrl);

    return () => {
      window.removeEventListener("popstate", syncListViewFromUrl);
    };
  }, [architectWorkspaceChrome]);

  useEffect(() => {
    setListViewState((current) => (current === urlListView ? current : urlListView));
  }, [urlListView]);

  const useDenseTable = listView === "table" && architectWorkspaceChrome;

  useReviewFindingsLastVisitPersist({
    runId: props.runId,
    enabled: architectWorkspaceChrome,
    filter: toolbar.filter,
    jobView: toolbar.jobView,
    searchQuery: toolbar.searchQuery,
    ownerFilter: toolbar.ownerFilter,
    domainFilter: toolbar.domainFilter,
    originFilter: toolbar.originFilter,
    groundingFilter: toolbar.groundingFilter,
    sort: toolbar.sort,
    classificationBand,
    hideGenericLowDensity});

  useEffect(() => {
    const onChecklistBand = () => {
      setClassificationBand("checklist");
    };

    window.addEventListener(COMMAND_PALETTE_FINDING_CHECKLIST_BAND_EVENT, onChecklistBand);

    return () => {
      window.removeEventListener(COMMAND_PALETTE_FINDING_CHECKLIST_BAND_EVENT, onChecklistBand);
    };
  }, []);

  const createHomeSurface = props.packageCommitted === false;
  const actorNodeCount = countActorNodesInGraphSnapshot(props.graphSnapshot);
  const showActorCountNotStored =
    props.analysisStagesComplete === true && actorNodeCount === null;
  const showActorEnginesQuietHint =
    props.analysisStagesComplete === true && actorNodeCount === 0;
  const triageCounts = deriveRunDetailFindingsTriageCounts(props.findings);
  const triageVisibleCount = props.triageVisibleCount ?? triageCounts.triageVisibleCount;
  const excludedSummaryLine = formatFindingsExcludedSummaryLine(triageCounts);
  const toolbarScopedFindings = filterFindingsForToolbar(
    props.findings,
    toolbar.filter,
    toolbar.ownerFilter,
    toolbar.domainFilter,
    toolbar.searchQuery,
    toolbar.jobView,
    toolbar.originFilter,
    toolbar.groundingFilter,
  );
  const { visibleFindings: confidenceVisibleScoped, hiddenByConfidenceCount } = applyFindingsConfidenceVisibility(
    toolbarScopedFindings,
    showLowConfidence,
  );
  const densityFilteredFindings =
    architectWorkspaceChrome && hideGenericLowDensity
      ? filterReviewDetailFindingsHideGeneric(confidenceVisibleScoped, true)
      : confidenceVisibleScoped;
  const bandScopedFindings =
    architectWorkspaceChrome
      ? filterFindingsByClassificationBand(densityFilteredFindings, classificationBand)
      : densityFilteredFindings;
  const classificationCounts = countFindingsByClassificationBand(densityFilteredFindings);
  const findingsBeforeSort = architectWorkspaceChrome ? bandScopedFindings : confidenceVisibleScoped;
  // Density order is the Working default behind the Trust then severity chip. Any other findingsSort is the order that chip wrote.
  const listFindingsBase =
    architectWorkspaceChrome && toolbar.sort === DEFAULT_REVIEW_FINDINGS_TOOLBAR_SORT
      ? sortReviewDetailFindingsBySignal(findingsBeforeSort)
      : sortFindingsForToolbar(findingsBeforeSort, toolbar.sort);
  const listFindings = applyVerifyHypothesesJobViewSort(listFindingsBase, toolbar.jobView);
  const visibleFindingIds = useMemo(() => new Set(listFindings.map((row) => row.findingId)), [listFindings]);
  const hiddenByFilterFindings = useMemo(
    () => toolbarScopedFindings.filter((row) => !visibleFindingIds.has(row.findingId)),
    [toolbarScopedFindings, visibleFindingIds],
  );
  const hiddenFilterHonesty = useMemo(
    () =>
      deriveFindingsHiddenFilterHonesty({
        toolbarFilteredCount: toolbarScopedFindings.length,
        visibleCount: listFindings.length,
        hiddenFindings: hiddenByFilterFindings}),
    [hiddenByFilterFindings, listFindings.length, toolbarScopedFindings.length],
  );
  const showAllFilteredFindings = () => {
    toolbar.setFilter("all");
    toolbar.setSearchQuery("");
    toolbar.clearOwnerFilter();
    toolbar.clearDomainFilter();
    toolbar.setOriginFilter("all");
    toolbar.setGroundingFilter("all");
    setClassificationBand("all");
    setShowLowConfidence(true);
    setShowAdvisory(true);
    setHideGenericLowDensity(false);
  };
  const { visibleFindings: confidenceGatedForCounts } = applyFindingsConfidenceVisibility(
    filterFindingsForToolbar(
      props.findings,
      "all",
      toolbar.ownerFilter,
      toolbar.domainFilter,
      toolbar.searchQuery,
      toolbar.jobView,
      toolbar.originFilter,
      toolbar.groundingFilter,
    ),
    showLowConfidence,
  );
  const exportFindings = buildWorkspaceCardRenderedFindings(listFindings, {
    showAdvisory,
    showMuted: false});
  const firstListedFinding = listFindings[0];
  const findingsSecondaryViewPresentation =
    !createHomeSurface && firstListedFinding !== undefined
      ? buildCanonicalObjectSecondaryView("finding", "reviewPackageFindingsTab", {
          runId: props.runId,
          findingId: firstListedFinding.findingId})
      : null;
  const metricPresentation = createHomeSurface
    ? architectureAssessmentFindingsPresentation(props.runId, triageVisibleCount)
    : reviewFindingsGovernanceQueuePresentation(props.runId, triageVisibleCount, workingInstrument, productLine);

  const metricCountEl = (
    <div className="mb-3" data-testid="run-detail-findings-metric-count">
      <SelfDescribingMetricCount
        presentation={metricPresentation}
        testId={
          createHomeSurface
            ? "run-detail-findings-assessment-metric"
            : "run-detail-findings-governance-metric"
        }
      />
    </div>
  );
  const sealedStreamCount = props.findings.filter((finding) => finding.streamBand !== "agent").length;
  const agentStreamCount = props.findings.filter((finding) => finding.streamBand === "agent").length;
  const showFindingStreamDualCount = architectWorkspaceChrome && (sealedStreamCount > 0 || agentStreamCount > 0);
  const findingsListProps = {
    runId: props.runId,
    architectureId: parentArchitectureId.length > 0 ? parentArchitectureId : null,
    findings: listFindings,
    sourceFindingsCount: props.findings.length,
    buyerPolishedShell: props.buyerPolishedShell,
    headlineFindingCount: props.headlineFindingCount,
    headlineWarningCount: props.headlineWarningCount,
    usingExplanationFallback: props.usingExplanationFallback,
    buyerSummaryOmitsAgentFindings: props.buyerSummaryOmitsAgentFindings,
    manifestRuleSetId: props.manifestRuleSetId,
    manifestRuleSetVersion: props.manifestRuleSetVersion,
    defaultExpandLowSeverity: false,
    providerNeutralWorkItems: props.providerNeutralWorkItems,
    architectureWorkItemContext: props.architectureWorkItemContext,
    packageCommitted: props.packageCommitted,
    analysisStagesComplete: props.analysisStagesComplete,
    onNavigateActivity: props.onNavigateActivity,
    onNavigateClarifications: props.onNavigateClarifications,
    confidenceVisibility: {
      showLowConfidence,
      onShowLowConfidenceChange: setShowLowConfidence,
      hiddenByConfidenceCount,
      managedExternally: true as const},
    advisoryVisibility: {
      showAdvisory,
      onShowAdvisoryChange: setShowAdvisory,
      managedExternally: true as const},
    structuralExecutionMode: props.structuralExecutionMode,
    activeFindingJobView: toolbar.jobView};
  const scopeEmptyWithoutProof = props.findings.length === 0 && props.analysisStagesComplete !== false
    && !canAssertScopedAbsence(props.analysisCoverage);
  const findingsListEl = scopeEmptyWithoutProof ? (
    <p className={OPERATOR_TYPOGRAPHY.helper} data-testid="findings-empty-coverage-unverified">
      No findings are available to display. This does not establish that the evaluated scope had no findings.
    </p>
  ) : useDenseTable ? (
    <RunDetailFindingsDenseTable
      runId={props.runId}
      architectureId={parentArchitectureId.length > 0 ? parentArchitectureId : null}
      findings={listFindings}
      storedFindingsCount={props.findings.length}
      showDensityScore={architectWorkspaceChrome}
      structuralExecutionMode={props.structuralExecutionMode}
    />
  ) : (
    <RunDetailFindingsCardViewLazy {...findingsListProps} />
  );
  const toolbarEl = (
    <div className="space-y-3" data-testid="run-detail-findings-toolbar-hero">
      <RunDetailFindingsHeaderPartialCaptureHonesty />
      {props.packageCommitted === true ? <RunFindingVerificationMethods runId={props.runId} /> : null}
      <AnalysisCoverageNotice coverage={props.analysisCoverage ?? null} />
      {architectWorkspaceChrome && showActorCountNotStored ? (
        <ActorDependentFindingsQuietEnginesHint show={true} hintKind="actor-count-not-stored" />
      ) : null}
      {architectWorkspaceChrome && showActorEnginesQuietHint ? (
        <ActorDependentFindingsQuietEnginesHint show={true} runId={props.runId} />
      ) : null}
      {architectWorkspaceChrome ? (
        <RunDetailFindingsListViewToggle workingMode={architectWorkspaceChrome} />
      ) : null}
      {architectWorkspaceChrome ? (
        <WorkingCareerRehearsalChooser source="findings" />
      ) : null}
      <RunDetailFindingsToolbar
      findings={confidenceGatedForCounts}
      renderedFindingCount={listFindings.length}
      toolbarFilteredCount={toolbarScopedFindings.length}
      hiddenByConfidenceCount={hiddenByConfidenceCount}
      excludedSummaryLine={excludedSummaryLine}
      filter={toolbar.filter}
      onFilterChange={toolbar.setFilter}
      jobView={toolbar.jobView}
      onJobViewChange={toolbar.setJobView}
      ownerFilter={toolbar.ownerFilter}
      onOwnerFilterChange={toolbar.setOwnerFilter}
      onClearOwnerFilter={toolbar.clearOwnerFilter}
      domainFilter={toolbar.domainFilter}
      onDomainFilterChange={toolbar.setDomainFilter}
      onClearDomainFilter={toolbar.clearDomainFilter}
      searchQuery={toolbar.searchQuery}
      onSearchQueryChange={toolbar.setSearchQuery}
      sort={toolbar.sort}
      onSortChange={toolbar.setSort}
      originFilter={toolbar.originFilter}
      onOriginFilterChange={toolbar.setOriginFilter}
      groundingFilter={toolbar.groundingFilter}
      onGroundingFilterChange={toolbar.setGroundingFilter}
      layout={createHomeSurface ? "compact" : "full"}
      packageCommitted={props.packageCommitted}
      onNaturalLanguageFilterApply={applyNaturalLanguageFacets}
      exportSlot={
        <FindingsItsmExportToolbar
          runId={props.runId}
          findings={exportFindings}
          totalFindingCount={listFindings.length}
          compact
          packageCommitted={props.packageCommitted}
          manifestVersionForExportGuard={props.manifestIdForExportGuard}
        />
      }
    />
    </div>
  );

  return (
    <FindingKeyboardTriageHost
      resolveRunId={(findingId) => (findingId.trim().length > 0 ? props.runId : null)}
      defaultFocusFirstFinding={isWorkingMode && parentArchitectureId.length > 0}
      resolveDispositionBlockedReason={(findingId) => {
        const finding = props.findings.find((row) => row.findingId === findingId);

        if (finding !== undefined && isFindingMergeConflictReviewFinding(finding)) {
          return "Resolve the merge conflict on inspect before disposing from the list.";
        }

        return null;
      }}
    >
    <div className="space-y-4" data-testid="run-detail-findings-workspace">
      <SimulatorRunRehearsalCaption
        structuralExecutionMode={props.structuralExecutionMode}
        testId="run-detail-findings-simulator-rehearsal-caption"
      />
      <FindingsWithheldBand
        runId={props.runId}
        withheld={props.withheldFindings ?? []}
        withheldListLoadState={props.withheldListLoadState ?? null}
      />
      <FindingMergeConflictListCue runId={props.runId} findings={props.findings} />
      {createHomeSurface && props.buyerPolishedShell !== true ? (
        <ArchitectureCreatedFindingsEvidenceOrientationStrip />
      ) : null}
      {findingsSecondaryViewPresentation !== null ? (
        <CanonicalObjectSecondaryViewStrip
          presentation={findingsSecondaryViewPresentation}
          testId="review-findings-secondary-view-strip"
          className="mb-3"
        />
      ) : null}
      {!createHomeSurface ? (
        <ReviewPackageGovernanceFindingsVocabularyRail
          runId={props.runId}
          parentArchitectureId={props.parentArchitectureId}
          currentSurfaceId="review-package-findings"
        />
      ) : null}
      {metricCountEl}
      {showFindingStreamDualCount ? (
        <p
          className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
          data-testid="run-detail-findings-stream-dual-count"
        >
          {formatFindingStreamDualCountLine(sealedStreamCount, agentStreamCount)}
        </p>
      ) : null}
      {props.buyerSummaryOmitsAgentFindings === true ? (
        <p
          className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
          data-testid="run-detail-buyer-summary-agent-findings-omission"
          role="status"
        >
          {BUYER_SUMMARY_AGENT_FINDINGS_OMISSION_LINE}
        </p>
      ) : null}
      {(props.findingsMissingFindingIdCount ?? 0) > 0 ? (
        <p
          className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
          data-testid="run-detail-findings-missing-finding-id"
          role="status"
        >
          {formatRunDetailFindingsMissingFindingIdLine(props.findingsMissingFindingIdCount ?? 0)}
        </p>
      ) : null}
      {hiddenFilterHonesty.hasHidden ? (
        <FindingsHiddenFilterHonestyBand honesty={hiddenFilterHonesty} onShowAll={showAllFilteredFindings} />
      ) : null}
      {!architectWorkspaceChrome
      && props.findings.length > 0
      && toolbarScopedFindings.length === 0
      && listFindings.length === 0
      && runDetailFindingsToolbarFilterActive({
        filter: toolbar.filter,
        jobView: toolbar.jobView,
        searchQuery: toolbar.searchQuery,
        ownerFilter: toolbar.ownerFilter,
        domainFilter: toolbar.domainFilter,
        originFilter: toolbar.originFilter,
        groundingFilter: toolbar.groundingFilter,
      }) ? (
        <div data-testid="guided-review-findings-toolbar-filter-empty">
          <p
            className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
            data-testid="guided-review-findings-toolbar-filter-empty-not-load-failure"
          >
            {GUIDED_REVIEW_FINDINGS_TOOLBAR_FILTER_EMPTY_NOT_LOAD_FAILURE_LINE}
          </p>
        </div>
      ) : null}
      {architectWorkspaceChrome
      && listFindings.length === 0
      && toolbarScopedFindings.length === 0
      && props.findings.length > 0
      && reviewFindingsLastVisitHasUrlParams(new URLSearchParams(searchParams.toString())) ? (
        <p
          className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
          data-testid="review-findings-last-visit-restore-not-load-failure"
        >
          {REVIEW_FINDINGS_LAST_VISIT_RESTORE_NOT_LOAD_FAILURE_LINE}
        </p>
      ) : null}
      <ReviewAssumptionConfirmationStrip
        runId={props.runId}
        findings={props.findings}
        requestAssumptionTexts={props.requestAssumptionTexts}
      />
      {!createHomeSurface ? <RootCauseClusterDispositionStrip findings={props.findings} runId={props.runId} /> : null}
      {architectWorkspaceChrome ? (
        <div className="space-y-2" data-testid="run-detail-findings-density-desk-controls">
          <p className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}>
            {INSIGHT_DENSITY_TYPED_ENGINE_HONESTY_LINE}
          </p>
          <EngineInsightNoveltyRatesFootnote />
          <Tabs
            value={classificationBand}
            variant="line"
            onValueChange={(next) => {
              setClassificationBand(next as ReviewFindingsClassificationBandId);
            }}
          >
            <TabsList
              aria-label="Finding classification bands"
              data-testid="run-detail-findings-classification-bands"
              className="flex flex-wrap justify-start"
            >
              {(
                [
                  ["decision-grade", `Decision-grade (${classificationCounts.decisionGrade})`],
                  ["checklist", `Checklist (${classificationCounts.checklist})`],
                  ["uncited", `Uncited (${classificationCounts.uncited})`],
                  ["all", `All (${densityFilteredFindings.length})`],
                ] as const
              ).map(([bandId, label]) => (
                <TabsTrigger key={bandId} value={bandId} data-testid={`run-detail-findings-band-${bandId}`}>
                  {label}
                </TabsTrigger>
              ))}
            </TabsList>
          </Tabs>
          {classificationBand === "decision-grade" && classificationCounts.checklist > 0 && listFindings.length === 0 ? (
            <p className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)} data-testid="run-detail-findings-checklist-remains-hint">
              {classificationCounts.checklist} checklist {classificationCounts.checklist === 1 ? "row remains" : "rows remain"} on this package — open the Checklist band to triage them.
            </p>
          ) : null}
          {classificationBand === "uncited" && listFindings.length === 0 && classificationCounts.uncited === 0 ? (
            <p
              className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
              data-testid="review-uncited-band-empty-not-load-failure"
            >
              {REVIEW_UNCITED_BAND_EMPTY_NOT_LOAD_FAILURE_LINE}
            </p>
          ) : null}
          {classificationCounts.unclassified > 0 ? (
            <p
              className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
              data-testid="run-detail-findings-unclassified-hint"
            >
              {classificationCounts.unclassified}{" "}
              {classificationCounts.unclassified === 1 ? "finding has" : "findings have"} no stored classification band
              — they are not decision-grade exports.
            </p>
          ) : null}
        </div>
      ) : null}
      {createHomeSurface ? (
        <>
          {findingsListEl}
          {toolbarEl}
        </>
      ) : (
        <>
          {toolbarEl}
          {findingsListEl}
        </>
      )}
    </div>
    </FindingKeyboardTriageHost>
  );
}
