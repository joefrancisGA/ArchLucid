"use client";

import { Download, FileText } from "lucide-react";
import { usePathname, useRouter, useSearchParams } from "next/navigation";
import { useCallback, useEffect, useState } from "react";


import { AiComparisonExplanationView } from "@/components/compare/AiComparisonExplanationView";
import { CompareRawManifestDiffSection } from "@/components/compare/CompareRawManifestDiffSection";
import { CompareResultsSectionNav } from "@/components/compare/CompareResultsSectionNav";
import { LegacyRunComparisonView } from "@/components/compare/LegacyRunComparisonView";
import { StructuredComparisonView } from "@/components/compare/StructuredComparisonView";
import { ClientErrorBoundary } from "@/components/ClientErrorBoundary";
import { DisclosureTriangleIndicator } from "@/components/DisclosureTriangleIndicator";
import { OperatorLoadingNotice } from "@/components/operator/OperatorShellMessage";
import { Button } from "@/components/ui/button";
import { BUYER_COMPARE_TECHNICAL_APPENDIX_LABEL } from "@/lib/buyer/buyer-polish-copy";
import {
  compareSponsorNarrativeDisclosureHrefFromSearch,
  parseCompareSponsorNarrativeOpenFromSearch,
} from "@/lib/insights/compare-sponsor-narrative-disclosure-url";
import {
  compareTechnicalAppendixDisclosureHrefFromSearch,
  parseCompareTechnicalAppendixOpenFromSearch,
} from "@/lib/insights/compare-technical-appendix-disclosure-url";
import { OPERATOR_DISCLOSURE_TRIGGER_CLASS, OPERATOR_LINK, OPERATOR_NAV_GROUP_LABEL, OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { cn } from "@/lib/utils";
import { CompareFindingCorrelationSection } from "@/app/(operator)/insights/compare-two-reviews/_sections/CompareFindingCorrelationSection";
import { CompareGovernanceDiffSection } from "@/app/(operator)/insights/compare-two-reviews/_sections/CompareGovernanceDiffSection";
import { ComparePairEvidenceCiteStrip } from "@/app/(operator)/insights/compare-two-reviews/_sections/ComparePairEvidenceCiteStrip";
import { resolveComparePairPrimaryFindingIds } from "@/lib/compare-pair-grounding-links";
import { readCachedLastOpenArchitectureId } from "@/lib/desk-continuity-preference";
import { CompareExecutionModeHonestyStrip } from "@/components/compare/CompareExecutionModeHonestyStrip";
import { SponsorExportSendHonestyStrip } from "@/components/exports/SponsorExportSendHonestyStrip";
import { RunDetailDeliverablesBlockedPrerequisiteLine } from "@/components/runs/RunDetailDeliverablesBlockedPrerequisiteLine";
import { downloadManifestCompareExport } from "@/lib/api/downloads-blob-trigger-manifest-compare-export";
import { downloadEndToEndCompareExport } from "@/lib/api/downloads-blob-trigger-end-to-end-compare-export";
import { toApiLoadFailure } from "@/lib/api-load-failure";
import { manifestCompareExportMutationBlockedReason } from "@/lib/compare/manifest-compare-export-mutation-blocked-reason";
import { showError } from "@/lib/toast";
import { CompareAgentResultsBlockedCallout } from "@/app/(operator)/insights/compare-two-reviews/_sections/CompareAgentResultsBlockedCallout";
import type { CompareResultsPanelViewModel } from "@/app/(operator)/insights/compare-two-reviews/_sections/use-compare-results-panel";
import { COMPARE_EXPORT_PDF_BLOCKED_NOT_LOAD_FAILURE_LINE } from "@/lib/architecture/compare-export-pdf-blocked-not-load-failure-copy";
import { COMPARE_EXPORT_DOCX_BLOCKED_NOT_LOAD_FAILURE_LINE } from "@/lib/architecture/compare-export-docx-blocked-not-load-failure-copy";
import { COMPARE_MANIFEST_EXPORT_BLOCKED_NOT_LOAD_FAILURE_LINE } from "@/lib/architecture/compare-manifest-export-blocked-not-load-failure-copy";
import { COMPARE_END_TO_END_EXPORT_BLOCKED_NOT_LOAD_FAILURE_LINE } from "@/lib/architecture/compare-end-to-end-export-blocked-not-load-failure-copy";
import { COMPARE_END_TO_END_EXPORT_STALE_INPUTS_NOT_LOAD_FAILURE_LINE } from "@/lib/architecture/compare-end-to-end-export-stale-inputs-not-load-failure-copy";
import { COMPARE_AI_NARRATIVE_MISSING_NOT_LOAD_FAILURE_LINE } from "@/lib/architecture/compare-ai-narrative-missing-not-load-failure-copy";
import { COMPARE_EXPORT_PDF_STALE_INPUTS_NOT_LOAD_FAILURE_LINE } from "@/lib/architecture/compare-export-pdf-stale-inputs-not-load-failure-copy";
import { COMPARE_EXPORT_DOCX_STALE_INPUTS_NOT_LOAD_FAILURE_LINE } from "@/lib/architecture/compare-export-docx-stale-inputs-not-load-failure-copy";
import { COMPARE_MANIFEST_EXPORT_STALE_INPUTS_NOT_LOAD_FAILURE_LINE } from "@/lib/architecture/compare-manifest-export-stale-inputs-not-load-failure-copy";

export function CompareResultsPanelDiffStack({
  viewModel,
}: {
  readonly viewModel: CompareResultsPanelViewModel;
}) {
  const router = useRouter();
  const pathname = usePathname() ?? "/";
  const searchParams = useSearchParams();
  const compareTechnicalAppendixOpenParam = searchParams.get("compareTechnicalAppendixOpen");
  const compareSponsorNarrativeOpenParam = searchParams.get("compareSponsorNarrativeOpen");
  const [technicalAppendixOpen, setTechnicalAppendixOpenState] = useState(() =>
    parseCompareTechnicalAppendixOpenFromSearch(compareTechnicalAppendixOpenParam),
  );
  const [sponsorNarrativeOpen, setSponsorNarrativeOpenState] = useState(() =>
    parseCompareSponsorNarrativeOpenFromSearch(compareSponsorNarrativeOpenParam),
  );

  const syncTechnicalAppendixOpenToUrl = useCallback(
    (open: boolean) => {
      router.replace(
        compareTechnicalAppendixDisclosureHrefFromSearch(searchParams.toString(), open, pathname),
        { scroll: false },
      );
    },
    [pathname, router, searchParams],
  );

  const setTechnicalAppendixOpen = useCallback(
    (open: boolean) => {
      setTechnicalAppendixOpenState(open);
      syncTechnicalAppendixOpenToUrl(open);
    },
    [syncTechnicalAppendixOpenToUrl],
  );

  const syncSponsorNarrativeOpenToUrl = useCallback(
    (open: boolean) => {
      router.replace(
        compareSponsorNarrativeDisclosureHrefFromSearch(searchParams.toString(), open, pathname),
        { scroll: false },
      );
    },
    [pathname, router, searchParams],
  );

  const setSponsorNarrativeOpen = useCallback(
    (open: boolean) => {
      setSponsorNarrativeOpenState(open);
      syncSponsorNarrativeOpenToUrl(open);
    },
    [syncSponsorNarrativeOpenToUrl],
  );

  useEffect(() => {
    setTechnicalAppendixOpenState(parseCompareTechnicalAppendixOpenFromSearch(compareTechnicalAppendixOpenParam));
  }, [compareTechnicalAppendixOpenParam]);

  useEffect(() => {
    setSponsorNarrativeOpenState(parseCompareSponsorNarrativeOpenFromSearch(compareSponsorNarrativeOpenParam));
  }, [compareSponsorNarrativeOpenParam]);

  const {
    hasResultsToNavigate,
    showStaleInputsWarning,
    lastComparedPair,
    golden,
    result,
    aiExplanation,
    comparisonNarrative,
    comparisonNarrativeLoading,
    buyerPolished = false,
    leftPickedSummary,
    rightPickedSummary,
    citeBaselineRunId,
    citeUpdatedRunId,
    showPairCiteStrip,
    showExecutionModeHonesty,
    governanceDiffState,
    verdictSummary,
    showDocxDownload,
    docxDownloading,
    docxError,
    docxExportBlockedReason,
    handleDownloadDocx,
    pdfDownloading,
    pdfError,
    pdfExportBlockedReason,
    handleDownloadPdf,
  } = viewModel;

  const leftRunId = viewModel.leftTrim;
  const rightRunId = viewModel.rightTrim;
  const exportLeftRunId = golden?.baseRunId ?? lastComparedPair?.left ?? "";
  const exportRightRunId = golden?.targetRunId ?? lastComparedPair?.right ?? "";
  const compareArchitectureId =
    searchParams.get("architectureId")?.trim() ?? readCachedLastOpenArchitectureId() ?? null;

  const [manifestExportBusy, setManifestExportBusy] = useState(false);
  const [endToEndExportBusy, setEndToEndExportBusy] = useState(false);
  const [manifestExportBlockedReason, setManifestExportBlockedReason] = useState<string | null>(null);
  const [endToEndExportBlockedReason, setEndToEndExportBlockedReason] = useState<string | null>(null);

  const handleDownloadManifestCompareExport = useCallback(async () => {
    if (golden === null || showStaleInputsWarning) {
      return;
    }

    setManifestExportBusy(true);
    setManifestExportBlockedReason(null);

    try {
      await downloadManifestCompareExport({
        leftRunId: golden.baseRunId,
        rightRunId: golden.targetRunId,
        leftManifestVersion: leftPickedSummary?.currentManifestVersion ?? leftPickedSummary?.goldenManifestId,
        rightManifestVersion: rightPickedSummary?.currentManifestVersion ?? rightPickedSummary?.goldenManifestId,
      });
    } catch (error: unknown) {
      const failure = toApiLoadFailure(error);
      const blocked = manifestCompareExportMutationBlockedReason(failure);
      setManifestExportBlockedReason(blocked);
      showError("Manifest compare export failed", blocked ?? failure.message);
    } finally {
      setManifestExportBusy(false);
    }
  }, [golden, showStaleInputsWarning, leftPickedSummary, rightPickedSummary]);

  const handleDownloadEndToEndCompareExport = useCallback(async () => {
    if (exportLeftRunId.trim().length === 0 || exportRightRunId.trim().length === 0) {
      return;
    }

    setEndToEndExportBusy(true);
    setEndToEndExportBlockedReason(null);

    try {
      await downloadEndToEndCompareExport({
        leftRunId: exportLeftRunId,
        rightRunId: exportRightRunId,
        format: "markdown",
      });
    } catch (error: unknown) {
      const failure = toApiLoadFailure(error);
      const blocked = manifestCompareExportMutationBlockedReason(failure);
      setEndToEndExportBlockedReason(blocked);
      showError("End-to-end compare export failed", blocked ?? failure.message);
    } finally {
      setEndToEndExportBusy(false);
    }
  }, [exportLeftRunId, exportRightRunId]);

  const leftCompareManifestVersion = (
    leftPickedSummary?.currentManifestVersion ?? leftPickedSummary?.goldenManifestId ?? ""
  ).trim();
  const rightCompareManifestVersion = (
    rightPickedSummary?.currentManifestVersion ?? rightPickedSummary?.goldenManifestId ?? ""
  ).trim();
  const compareExportPackageSealed =
    leftCompareManifestVersion.length > 0 && rightCompareManifestVersion.length > 0;

  return (
    <>
      {hasResultsToNavigate ? (
        <div className="flex flex-col gap-3" data-testid="compare-results-action-bar">
          <div className="flex flex-col gap-3 lg:flex-row lg:items-start lg:justify-between">
            <CompareResultsSectionNav
              showStructured={golden !== null}
              showFindingCorrelation={golden !== null}
              showGovernanceDiff={golden !== null}
              showRawManifestDiff={golden !== null}
              showTechnicalAppendix={result !== null}
              showAiExplanation={aiExplanation !== null}
              buyerPolished={buyerPolished}
              className="flex-1"
            />
            <div className="flex shrink-0 flex-col items-stretch gap-2 sm:flex-row lg:items-end">
            {showDocxDownload ? (
              <Button
                type="button"
                variant="outline"
                size="sm"
                disabled={showStaleInputsWarning || docxDownloading || pdfDownloading}
                onClick={() => void handleDownloadDocx()}
                className={cn(OPERATOR_LINK.inline, "inline-flex items-center gap-1.5 text-sm")}
                data-testid="compare-download-docx-button"
              >
                <FileText className="h-4 w-4" aria-hidden />
                {docxDownloading ? "Downloading DOCX…" : "Download DOCX package"}
              </Button>
            ) : null}
            {golden !== null ? (
              <Button
                type="button"
                variant="outline"
                size="sm"
                disabled={showStaleInputsWarning || manifestExportBusy || endToEndExportBusy || docxDownloading || pdfDownloading}
                onClick={() => void handleDownloadManifestCompareExport()}
                className={cn(OPERATOR_LINK.inline, "inline-flex items-center gap-1.5 text-sm")}
                data-testid="compare-download-manifest-compare-export-button"
              >
                <Download className="h-4 w-4" aria-hidden />
                {manifestExportBusy ? "Downloading compare export…" : "Download compare export (Markdown)"}
              </Button>
            ) : null}
            {exportLeftRunId.trim().length > 0 && exportRightRunId.trim().length > 0 ? (
              <Button
                type="button"
                variant="outline"
                size="sm"
                disabled={showStaleInputsWarning || endToEndExportBusy || manifestExportBusy || docxDownloading || pdfDownloading}
                onClick={() => void handleDownloadEndToEndCompareExport()}
                className={cn(OPERATOR_LINK.inline, "inline-flex items-center gap-1.5 text-sm")}
                data-testid="compare-download-end-to-end-compare-export-button"
              >
                <Download className="h-4 w-4" aria-hidden />
                {endToEndExportBusy ? "Downloading end-to-end export…" : "Download end-to-end compare export"}
              </Button>
            ) : null}
            <Button
              variant="outline"
              size="sm"
              onClick={() => void handleDownloadPdf()}
              disabled={showStaleInputsWarning || pdfDownloading}
              data-testid="compare-download-pdf-button"
            >
              <Download className="h-4 w-4" aria-hidden focusable={false} />
              {pdfDownloading ? "Generating PDF…" : "Download PDF report"}
            </Button>
            {showStaleInputsWarning && lastComparedPair !== null ? (
              <p className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)} data-testid="compare-export-pdf-stale-inputs-not-load-failure">
                {COMPARE_EXPORT_PDF_STALE_INPUTS_NOT_LOAD_FAILURE_LINE}
              </p>
            ) : null}
            {showStaleInputsWarning && lastComparedPair !== null ? (
              <p className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)} data-testid="compare-export-docx-stale-inputs-not-load-failure">
                {COMPARE_EXPORT_DOCX_STALE_INPUTS_NOT_LOAD_FAILURE_LINE}
              </p>
            ) : null}
            {showStaleInputsWarning && golden !== null ? (
              <p className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)} data-testid="compare-manifest-export-stale-inputs-not-load-failure">
                {COMPARE_MANIFEST_EXPORT_STALE_INPUTS_NOT_LOAD_FAILURE_LINE}
              </p>
            ) : null}
            {pdfError ? (
              <div className="space-y-1">
                <p role="alert" className={cn("text-red-600 dark:text-red-400", OPERATOR_TYPOGRAPHY.helper)}>
                  {pdfError}
                </p>
                {pdfExportBlockedReason !== null ? (
                  <p className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)} data-testid="compare-export-pdf-blocked-not-load-failure">
                    {COMPARE_EXPORT_PDF_BLOCKED_NOT_LOAD_FAILURE_LINE}
                  </p>
                ) : null}
              </div>
            ) : null}
            {docxError ? (
              <div className="space-y-1">
                <p role="alert" className={cn("text-red-600 dark:text-red-400", OPERATOR_TYPOGRAPHY.helper)}>
                  {docxError}
                </p>
                {docxExportBlockedReason !== null ? (
                  <p className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)} data-testid="compare-export-docx-blocked-not-load-failure">
                    {COMPARE_EXPORT_DOCX_BLOCKED_NOT_LOAD_FAILURE_LINE}
                  </p>
                ) : null}
              </div>
            ) : null}
            {manifestExportBlockedReason !== null ? (
              <>
                <p className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)} data-testid="compare-manifest-export-blocked-not-load-failure">
                  {COMPARE_MANIFEST_EXPORT_BLOCKED_NOT_LOAD_FAILURE_LINE}
                </p>
                <RunDetailDeliverablesBlockedPrerequisiteLine
                  packageSealed={compareExportPackageSealed}
                  testIdSuffix="compare-manifest-export"
                />
              </>
            ) : null}
            {showStaleInputsWarning && exportLeftRunId.trim().length > 0 && exportRightRunId.trim().length > 0 ? (
              <p className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)} data-testid="compare-end-to-end-export-stale-inputs-not-load-failure">
                {COMPARE_END_TO_END_EXPORT_STALE_INPUTS_NOT_LOAD_FAILURE_LINE}
              </p>
            ) : null}
            {endToEndExportBlockedReason !== null ? (
              <>
                <p className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)} data-testid="compare-end-to-end-export-blocked-not-load-failure">
                  {COMPARE_END_TO_END_EXPORT_BLOCKED_NOT_LOAD_FAILURE_LINE}
                </p>
                <RunDetailDeliverablesBlockedPrerequisiteLine
                  packageSealed={compareExportPackageSealed}
                  testIdSuffix="compare-end-to-end-export"
                />
              </>
            ) : null}
            </div>
          </div>
          <SponsorExportSendHonestyStrip className="lg:max-w-xl" testIdPrefix="compare-export" />
        </div>
      ) : null}

      <CompareAgentResultsBlockedCallout leftRunId={leftRunId} rightRunId={rightRunId} />

      {showPairCiteStrip ? (
        <ComparePairEvidenceCiteStrip
          baselineRunId={citeBaselineRunId}
          updatedRunId={citeUpdatedRunId}
          showStaleCurrentEffectiveHonesty={viewModel.usesCurrentEffectiveOnly === true && showStaleInputsWarning}
          groundingOptions={{
            ...resolveComparePairPrimaryFindingIds(
              viewModel.findingCorrelationState.lifecycleRecords,
            ),
            architectureId: compareArchitectureId,
          }}
        />
      ) : null}

      <ClientErrorBoundary title="Comparison results failed to render">
        {showExecutionModeHonesty ? (
          <CompareExecutionModeHonestyStrip
            baselineRunId={citeBaselineRunId}
            updatedRunId={citeUpdatedRunId}
            baselinePickedSummary={leftPickedSummary}
            updatedPickedSummary={rightPickedSummary}
          />
        ) : null}

        {comparisonNarrativeLoading ? (
          <OperatorLoadingNotice>
            <strong>Generating comparison narrative.</strong>
          </OperatorLoadingNotice>
        ) : null}

        {golden !== null
          && !comparisonNarrativeLoading
          && comparisonNarrative === null
          && viewModel.aiFailure === null
          && !viewModel.aiLoading ? (
          <p
            className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
            data-testid="compare-ai-narrative-missing-not-load-failure"
          >
            {COMPARE_AI_NARRATIVE_MISSING_NOT_LOAD_FAILURE_LINE}
          </p>
        ) : null}

        {comparisonNarrative !== null ? (
          <div
            className={cn(
              "rounded-md border border-neutral-200 bg-al-surface-raised dark:border-neutral-800 px-4 py-3 leading-relaxed",
              OPERATOR_TYPOGRAPHY.body,
            )}
            role="status"
            data-testid="compare-ask-narrative-banner"
          >
            <p className={cn("m-0 mb-1 uppercase tracking-wide text-al-text-secondary dark:text-neutral-200", OPERATOR_NAV_GROUP_LABEL)}>
              ✦ AI narrative
            </p>
            <p className="m-0 whitespace-pre-wrap">{comparisonNarrative}</p>
          </div>
        ) : null}

        {golden !== null && (
          <StructuredComparisonView
            golden={golden}
            baselinePickedSummary={leftPickedSummary}
            updatedPickedSummary={rightPickedSummary}
            buyerCompareUi={buyerPolished}
            summaryHighlightsForFold={verdictSummary?.summaryHighlightsForFold}
          />
        )}

        {golden !== null ? (
          <CompareFindingCorrelationSection
            baselineRunId={golden.baseRunId}
            targetRunId={golden.targetRunId}
            compareIncludesUnsealedReview={
              (viewModel.leftSummaryBlockedReason ?? null) !== null
              || (viewModel.rightSummaryBlockedReason ?? null) !== null
            }
          />
        ) : null}

        {golden !== null ? (
          <CompareGovernanceDiffSection
            baselineRunId={golden.baseRunId}
            targetRunId={golden.targetRunId}
            preloaded={governanceDiffState}
            baselineRequestId={leftPickedSummary?.requestId}
            targetRequestId={rightPickedSummary?.requestId}
          />
        ) : null}

        {golden !== null ? (
          <CompareRawManifestDiffSection
            baselineRunId={golden.baseRunId}
            updatedRunId={golden.targetRunId}
            baselinePickedSummary={leftPickedSummary}
            updatedPickedSummary={rightPickedSummary}
            buyerPolished={buyerPolished}
          />
        ) : null}

        {result !== null ? (
          <details
            id="compare-technical"
            className="group mt-6 rounded-lg border border-dashed border-neutral-300 bg-neutral-50/50 p-4 dark:border-neutral-600 dark:bg-neutral-900/30"
            open={technicalAppendixOpen}
            onToggle={(event) => {
              setTechnicalAppendixOpen((event.currentTarget as HTMLDetailsElement).open);
            }}
          >
            <summary className={cn("flex cursor-pointer items-center gap-2 text-al-text-primary marker:content-none [&::-webkit-details-marker]:hidden", OPERATOR_DISCLOSURE_TRIGGER_CLASS)}>
              <DisclosureTriangleIndicator />
              <h2 className={cn("m-0 inline text-al-text-primary", OPERATOR_TYPOGRAPHY.sectionTitle)}>
                {buyerPolished ? BUYER_COMPARE_TECHNICAL_APPENDIX_LABEL : "Technical details — supplementary review-level comparison"}
              </h2>
            </summary>
            <div className="mt-4">
              <LegacyRunComparisonView result={result} />
            </div>
          </details>
        ) : null}

        {aiExplanation !== null ? (
          <details
            id="compare-ai"
            className="group mt-6 rounded-lg border border-neutral-200 bg-white dark:border-neutral-700 dark:bg-neutral-950"
            open={sponsorNarrativeOpen}
            onToggle={(event) => {
              setSponsorNarrativeOpen((event.currentTarget as HTMLDetailsElement).open);
            }}
          >
            <summary className={cn("flex cursor-pointer list-none items-center gap-2 px-4 py-3 text-al-text-primary outline-none ring-offset-2 marker:content-none focus-visible:outline focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-[var(--al-accent-border-focus)] [&::-webkit-details-marker]:hidden", OPERATOR_DISCLOSURE_TRIGGER_CLASS)}>
              <DisclosureTriangleIndicator />
              <h2 className={cn("m-0 inline text-al-text-primary", OPERATOR_TYPOGRAPHY.sectionTitle)}>
                Sponsor narrative (AI-generated)
              </h2>
            </summary>
            <div className="border-t border-neutral-200 px-4 pb-2 dark:border-neutral-700">
              <AiComparisonExplanationView
                explanation={aiExplanation}
                structuredSecurityChangeCount={golden?.securityChanges.length ?? null}
                structuredCostChangeCount={golden?.costChanges.length ?? null}
              />
            </div>
          </details>
        ) : null}
      </ClientErrorBoundary>
    </>
  );
}
