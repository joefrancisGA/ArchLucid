"use client";

import { useEffect, useRef } from "react";

import { canonicalizeDemoRunId } from "@/lib/demo-run-canonical";

import { COMPARE_TWO_REVIEWS_PATH } from "@/lib/compare-two-reviews-route";
import { BUYER_COMPARE_PAGE_TITLE, BUYER_COMPARE_PRIMARY_ACTION_LABEL } from "@/lib/buyer/buyer-polish-copy";
import { useCompareFormUrlSync } from "@/app/(operator)/insights/compare-two-reviews/_sections/use-compare-form-url-sync";
import { useCompareFormRunSelection } from "@/app/(operator)/insights/compare-two-reviews/_sections/use-compare-form-run-selection";
import { useCompareFormDiffSubmit } from "@/app/(operator)/insights/compare-two-reviews/_sections/use-compare-form-diff-submit";
import { comparePickerFootnote } from "@/app/(operator)/insights/compare-two-reviews/_sections/compare-page-helpers";
import { COMPARE_PAGE_SUBTITLE } from "@/app/(operator)/insights/compare-two-reviews/_sections/ComparePageIntro";

export type UseCompareFormOptions = {
  readonly basePathname?: string;
};

export function useCompareForm(options: UseCompareFormOptions = {}) {
  const runCompareForPairRef = useRef<(left: string, right: string) => Promise<void>>(async () => {});
  const syncSelectionToUrlRef = useRef<(priorRunId: string, laterRunId: string) => void>(() => {});

  const selection = useCompareFormRunSelection({ syncSelectionToUrlRef });

  const diff = useCompareFormDiffSubmit({
    leftTrim: selection.leftTrim,
    rightTrim: selection.rightTrim,
    sameCanonicalRunIdsBlocked: selection.sameCanonicalRunIdsBlocked,
    hasPrefilledSelection: selection.hasPrefilledSelection,
    buyerCompareHasUrlPair: selection.buyerCompareHasUrlPair,
    buyerPolished: selection.buyerPolished,
    insufficientForCompare: selection.insufficientForCompare,
    pickClaimsIntakePair: selection.pickClaimsIntakePair,
  });

  runCompareForPairRef.current = diff.runCompareForPair;

  const urlSync = useCompareFormUrlSync({
    setLeftRunId: selection.setLeftRunId,
    setRightRunId: selection.setRightRunId,
    runCompareForPair: (left, right) => runCompareForPairRef.current(left, right),
    basePathname: options.basePathname,
  });

  syncSelectionToUrlRef.current = urlSync.syncSelectionToUrl;

  useEffect(() => {
    diff.setLeftPickedSummary((prev) => {
      if (prev === null) {
        return null;
      }

      if (
        canonicalizeDemoRunId(prev.runId).toLowerCase() !==
        canonicalizeDemoRunId(selection.leftRunId.trim()).toLowerCase()
      ) {
        return null;
      }

      return prev;
    });
  }, [diff.setLeftPickedSummary, selection.leftRunId]);

  useEffect(() => {
    diff.setRightPickedSummary((prev) => {
      if (prev === null) {
        return null;
      }

      if (
        canonicalizeDemoRunId(prev.runId).toLowerCase() !==
        canonicalizeDemoRunId(selection.rightRunId.trim()).toLowerCase()
      ) {
        return null;
      }

      return prev;
    });
  }, [diff.setRightPickedSummary, selection.rightRunId]);

  return {
    comparePagePath: options.basePathname ?? COMPARE_TWO_REVIEWS_PATH,
    comparePageSubtitle: COMPARE_PAGE_SUBTITLE,
    buyerComparePageTitle: BUYER_COMPARE_PAGE_TITLE,
    buyerComparePrimaryActionLabel: BUYER_COMPARE_PRIMARY_ACTION_LABEL,
    leftRunId: selection.leftRunId,
    rightRunId: selection.rightRunId,
    setLeftRunId: selection.setLeftRunId,
    setRightRunId: selection.setRightRunId,
    result: diff.result,
    golden: diff.golden,
    legacyFailure: diff.legacyFailure,
    goldenFailure: diff.goldenFailure,
    legacyMalformed: diff.legacyMalformed,
    goldenMalformed: diff.goldenMalformed,
    loading: diff.loading,
    aiExplanation: diff.aiExplanation,
    aiFailure: diff.aiFailure,
    aiMalformed: diff.aiMalformed,
    aiLoading: diff.aiLoading,
    comparisonNarrative: diff.comparisonNarrative,
    comparisonNarrativeLoading: diff.comparisonNarrativeLoading,
    lastComparedPair: diff.lastComparedPair,
    leftPickedSummary: diff.leftPickedSummary,
    rightPickedSummary: diff.rightPickedSummary,
    leftSummaryBlockedReason: diff.leftSummaryBlockedReason,
    rightSummaryBlockedReason: diff.rightSummaryBlockedReason,
    continueLastPair: diff.continueLastPair,
    syncSelectionToUrl: urlSync.syncSelectionToUrl,
    handleLeftRunIdChange: selection.handleLeftRunIdChange,
    handleRightRunIdChange: selection.handleRightRunIdChange,
    setLeftPickedSummary: diff.setLeftPickedSummary,
    setRightPickedSummary: diff.setRightPickedSummary,
    leftTrim: selection.leftTrim,
    rightTrim: selection.rightTrim,
    sameCanonicalRunIdsBlocked: selection.sameCanonicalRunIdsBlocked,
    leftFootnote: comparePickerFootnote(selection.leftTrim, diff.leftPickedSummary),
    rightFootnote: comparePickerFootnote(selection.rightTrim, diff.rightPickedSummary),
    pairAligned: diff.pairAligned,
    showStaleInputsWarning: diff.showStaleInputsWarning,
    compareHasRenderableOutcome: diff.compareHasRenderableOutcome,
    compareInsightFirstLayout: diff.compareInsightFirstLayout,
    compareChecklistSteps: diff.compareChecklistSteps,
    compareChecklistEmphasizedStepId: diff.compareChecklistEmphasizedStepId,
    onCompare: diff.onCompare,
    loadAiExplanation: diff.loadAiExplanation,
    hasResultsToNavigate: diff.hasResultsToNavigate,
    buyerPolished: selection.buyerPolished,
    finalizedCount: selection.finalizedCount,
    leftPickerLabel: selection.leftPickerLabel,
    rightPickerLabel: selection.rightPickerLabel,
    pickClaimsIntakePair: selection.pickClaimsIntakePair,
    urlPairComplete: selection.urlPairComplete,
    showInsufficientFinalized: diff.showInsufficientFinalized,
    showEmptyComparisonOutput: diff.showEmptyComparisonOutput,
    loadBuyerSampleComparison: diff.loadBuyerSampleComparison,
    showRelatedReviewLinks:
      selection.showRelatedReviewLinks ||
      (diff.lastComparedPair !== null &&
        (diff.lastComparedPair.left.length > 0 || diff.lastComparedPair.right.length > 0)),
    showContinueLastComparisonRow: diff.showContinueLastComparisonRow,
    architectureId: selection.architectureId,
  };
}
