"use client";

import Link from "next/link";
import { usePathname, useRouter, useSearchParams } from "next/navigation";
import { useCallback, useEffect, useState } from "react";

import { CompareComparisonTrustBanner } from "@/components/compare/CompareComparisonTrustBanner";
import { CompareVerdictSummary } from "@/components/compare/CompareVerdictSummary";
import { DisclosureTriangleIndicator } from "@/components/DisclosureTriangleIndicator";
import { OperatorApiProblem } from "@/components/operator/OperatorApiProblem";
import {
  OperatorLoadingNotice,
  OperatorMalformedCallout,
  OperatorTryNext,
  OperatorWarningCallout,
} from "@/components/operator/OperatorShellMessage";
import { SponsorLensCompareSummaryPanel } from "@/components/compare/SponsorLensCompareSummaryPanel";
import { compareExplainMutationBlockedReason } from "@/lib/compare/compare-explain-mutation-blocked-reason";
import { compareRunPairBlockedReason } from "@/lib/compare/compare-run-pair-blocked-reason";
import { compareRunHeadingLabel } from "@/lib/compare-run-display";
import {
  compareStaleInputsTechnicalIdsDisclosureHrefFromSearch,
  parseCompareStaleInputsTechnicalIdsOpenFromSearch,
} from "@/lib/compare/compare-stale-inputs-technical-ids-disclosure-url";
import { OPERATOR_DISCLOSURE_TRIGGER_CLASS, OPERATOR_LINK, OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { cn } from "@/lib/utils";
import { ComparePinToDeskActions } from "@/app/(operator)/insights/compare-two-reviews/_sections/ComparePinToDeskActions";
import { resolveComparePairPrimaryFindingIds } from "@/lib/compare-pair-grounding-links";
import { readCachedLastOpenArchitectureId } from "@/lib/desk-continuity-preference";
import { CompareClassificationBandDeltaPanel } from "@/app/(operator)/insights/compare-two-reviews/_sections/CompareClassificationBandDeltaPanel";
import { CompareTreatmentBandDeltaPanel } from "@/app/(operator)/insights/compare-two-reviews/_sections/CompareTreatmentBandDeltaPanel";
import { CompareRoiHeadlineDeltaPanel } from "@/app/(operator)/insights/compare-two-reviews/_sections/CompareRoiHeadlineDeltaPanel";
import { CompareGateOutcomeDeltaPanel } from "@/app/(operator)/insights/compare-two-reviews/_sections/CompareGateOutcomeDeltaPanel";
import { ComparePackAssignmentDeltaPanel } from "@/app/(operator)/insights/compare-two-reviews/_sections/ComparePackAssignmentDeltaPanel";
import { CompareExecutionModeDeltaPanel } from "@/app/(operator)/insights/compare-two-reviews/_sections/CompareExecutionModeDeltaPanel";
import { CompareSemanticSupportBandDeltaPanel } from "@/app/(operator)/insights/compare-two-reviews/_sections/CompareSemanticSupportBandDeltaPanel";
import { COMPARE_RESULTS_STALE_INPUTS_NOT_LOAD_FAILURE_LINE } from "@/lib/architecture/compare-results-stale-inputs-not-load-failure-copy";
import { COMPARE_PAIR_BLOCKED_AGGREGATE_NOT_EMPTY_COMPARE_LINE } from "@/lib/architecture/compare-pair-blocked-aggregate-not-empty-compare-copy";
import { COMPARE_AI_EXPLAIN_BLOCKED_NOT_EMPTY_NARRATIVE_LINE } from "@/lib/architecture/compare-ai-explain-blocked-not-empty-narrative-copy";
import { COMPARE_AI_MALFORMED_NOT_BLOCKED_EXPLAIN_LINE } from "@/lib/architecture/compare-ai-malformed-not-blocked-explain-copy";
import { CompareResultsStaleInputsPartialHonesty } from "@/app/(operator)/insights/compare-two-reviews/_sections/CompareResultsStaleInputsPartialHonesty";
import { CompareProvenanceDeltaBand } from "@/app/(operator)/insights/compare-two-reviews/_sections/CompareProvenanceDeltaBand";
import { CompareQualityDeltaPanel } from "@/app/(operator)/insights/compare-two-reviews/_sections/CompareQualityDeltaPanel";
import { deriveCompareQualityDeltaFromGolden } from "@/lib/review-quality/compare-quality-delta";
import type { CompareResultsPanelViewModel } from "@/app/(operator)/insights/compare-two-reviews/_sections/use-compare-results-panel";

export function CompareResultsPanelVerdictChrome({
  viewModel,
}: {
  readonly viewModel: CompareResultsPanelViewModel;
}) {
  const router = useRouter();
  const pathname = usePathname() ?? "/";
  const searchParams = useSearchParams();
  const compareStaleInputsTechnicalIdsOpenParam = searchParams.get("compareStaleInputsTechnicalIdsOpen");
  const [staleInputsTechnicalIdsOpen, setStaleInputsTechnicalIdsOpenState] = useState(() =>
    parseCompareStaleInputsTechnicalIdsOpenFromSearch(compareStaleInputsTechnicalIdsOpenParam),
  );

  const syncStaleInputsTechnicalIdsOpenToUrl = useCallback(
    (open: boolean) => {
      router.replace(
        compareStaleInputsTechnicalIdsDisclosureHrefFromSearch(searchParams.toString(), open, pathname),
        { scroll: false },
      );
    },
    [pathname, router, searchParams],
  );

  const setStaleInputsTechnicalIdsOpen = useCallback(
    (open: boolean) => {
      setStaleInputsTechnicalIdsOpenState(open);
      syncStaleInputsTechnicalIdsOpenToUrl(open);
    },
    [syncStaleInputsTechnicalIdsOpenToUrl],
  );

  useEffect(() => {
    setStaleInputsTechnicalIdsOpenState(
      parseCompareStaleInputsTechnicalIdsOpenFromSearch(compareStaleInputsTechnicalIdsOpenParam),
    );
  }, [compareStaleInputsTechnicalIdsOpenParam]);

  const {
    showStaleInputsWarning,
    lastComparedPair,
    leftPickedSummary,
    rightPickedSummary,
    loading,
    leftTrim,
    rightTrim,
    aiLoading,
    legacyFailure,
    legacyMalformed,
    goldenFailure,
    goldenMalformed,
    aiFailure,
    aiMalformed,
    golden,
    summarizeCue,
    liveAnnouncement,
    showTrustBanner,
    trustExecutionModeHonesty,
    usesCurrentEffectiveOnly,
    hasAiNarrative,
    showLoadedComparisonChrome,
    showVerdictSummary,
    verdictSummary,
    findingCorrelationState,
    semanticSupportBandDeltaState,
    roiHeadlineDeltaState,
    gateOutcomeDeltaState,
    packAssignmentDeltaView,
    executionModeDeltaView,
    newFindingTrustLanes,
    result,
  } = viewModel;
  const legacyCompareBlockedReason = compareRunPairBlockedReason(legacyFailure);
  const goldenCompareBlockedReason = compareRunPairBlockedReason(goldenFailure);
  const aiCompareBlockedReason =
    compareRunPairBlockedReason(aiFailure) ?? compareExplainMutationBlockedReason(aiFailure);

  const compareArchitectureId =
    searchParams.get("architectureId")?.trim() ?? readCachedLastOpenArchitectureId() ?? null;

  return (
    <>
      <div className="sr-only" aria-live="polite" aria-atomic="true" data-testid="compare-results-live-region">
        {liveAnnouncement}
      </div>
      {showTrustBanner ? (
        <CompareComparisonTrustBanner
          executionModeHonesty={trustExecutionModeHonesty}
          usesCurrentEffectiveOnly={usesCurrentEffectiveOnly}
          hasAiNarrative={hasAiNarrative}
          compareIncludesUnsealedReview={
            (viewModel.leftSummaryBlockedReason ?? null) !== null
            || (viewModel.rightSummaryBlockedReason ?? null) !== null
          }
        />
      ) : null}

      {showLoadedComparisonChrome ? (
        <SponsorLensCompareSummaryPanel
          golden={golden}
          executionModeHonesty={trustExecutionModeHonesty}
          governanceDiff={viewModel.governanceDiffState.view}
          compareIncludesUnsealedReview={
            (viewModel.leftSummaryBlockedReason ?? null) !== null
            || (viewModel.rightSummaryBlockedReason ?? null) !== null
          }
        />
      ) : null}

      {showVerdictSummary && golden !== null ? (
        <CompareVerdictSummary
          golden={golden}
          baselinePickedSummary={leftPickedSummary}
          updatedPickedSummary={rightPickedSummary}
          compareIncludesUnsealedReview={
            (viewModel.leftSummaryBlockedReason ?? null) !== null
            || (viewModel.rightSummaryBlockedReason ?? null) !== null
          }
        />
      ) : null}

      {golden !== null ? (
        <CompareProvenanceDeltaBand
          baselineRunId={golden.baseRunId}
          targetRunId={golden.targetRunId}
          baselinePickedSummary={leftPickedSummary}
          targetPickedSummary={rightPickedSummary}
          manifestDiffs={result?.manifestComparison?.diffs}
          groundingOptions={{
            ...resolveComparePairPrimaryFindingIds(findingCorrelationState.lifecycleRecords),
            architectureId: compareArchitectureId,
          }}
          showPartialInventoryManifestHonesty={viewModel.showPartialInventoryFootnote === true}
        />
      ) : null}

      {golden !== null ? (
        <CompareQualityDeltaPanel
          counts={
            findingCorrelationState.compareQualityDelta ?? deriveCompareQualityDeltaFromGolden(golden)
          }
          newFindingTrustLanes={newFindingTrustLanes}
          compareIncludesUnsealedReview={
            (viewModel.leftSummaryBlockedReason ?? null) !== null
            || (viewModel.rightSummaryBlockedReason ?? null) !== null
          }
          baselinePickedSummary={leftPickedSummary}
          updatedPickedSummary={rightPickedSummary}
        />
      ) : null}

      {golden !== null && !showStaleInputsWarning ? (
        <CompareSemanticSupportBandDeltaPanel
          loading={semanticSupportBandDeltaState.loading}
          view={semanticSupportBandDeltaState.view}
          showZeroCountsUnsealedHonesty={
            semanticSupportBandDeltaState.semanticBandAllZero && ((viewModel.leftSummaryBlockedReason ?? null) !== null
              || (viewModel.rightSummaryBlockedReason ?? null) !== null)
          }
          showNonZeroCountsUnsealedHonesty={
            !semanticSupportBandDeltaState.semanticBandAllZero && ((viewModel.leftSummaryBlockedReason ?? null) !== null
              || (viewModel.rightSummaryBlockedReason ?? null) !== null)
          }
          baselinePickedSummary={leftPickedSummary}
          updatedPickedSummary={rightPickedSummary}
        />
      ) : null}

      {golden !== null ? (
        <CompareClassificationBandDeltaPanel
          loading={semanticSupportBandDeltaState.loading}
          view={semanticSupportBandDeltaState.classificationView}
          showZeroCountsUnsealedHonesty={
            semanticSupportBandDeltaState.classificationBandAllZero
            && ((viewModel.leftSummaryBlockedReason ?? null) !== null
              || (viewModel.rightSummaryBlockedReason ?? null) !== null)
          }
          showNonZeroCountsUnsealedHonesty={
            !semanticSupportBandDeltaState.classificationBandAllZero
            && ((viewModel.leftSummaryBlockedReason ?? null) !== null
              || (viewModel.rightSummaryBlockedReason ?? null) !== null)
          }
          baselinePickedSummary={leftPickedSummary}
          updatedPickedSummary={rightPickedSummary}
        />
      ) : null}

      {golden !== null ? (
        <CompareTreatmentBandDeltaPanel
          loading={semanticSupportBandDeltaState.loading}
          view={semanticSupportBandDeltaState.treatmentView}
          showZeroCountsUnsealedHonesty={
            semanticSupportBandDeltaState.treatmentBandAllZero && ((viewModel.leftSummaryBlockedReason ?? null) !== null
              || (viewModel.rightSummaryBlockedReason ?? null) !== null)
          }
          showNonZeroCountsUnsealedHonesty={
            !semanticSupportBandDeltaState.treatmentBandAllZero && ((viewModel.leftSummaryBlockedReason ?? null) !== null
              || (viewModel.rightSummaryBlockedReason ?? null) !== null)
          }
          baselinePickedSummary={leftPickedSummary}
          updatedPickedSummary={rightPickedSummary}
        />
      ) : null}

      {golden !== null ? (
        <CompareRoiHeadlineDeltaPanel
          loading={roiHeadlineDeltaState.loading}
          view={roiHeadlineDeltaState.view}
          showZeroEstimatesUnsealedHonesty={
            roiHeadlineDeltaState.roiHeadlineAllZero && ((viewModel.leftSummaryBlockedReason ?? null) !== null
              || (viewModel.rightSummaryBlockedReason ?? null) !== null)
          }
          showNonZeroEstimatesUnsealedHonesty={
            !roiHeadlineDeltaState.roiHeadlineAllZero && ((viewModel.leftSummaryBlockedReason ?? null) !== null
              || (viewModel.rightSummaryBlockedReason ?? null) !== null)
          }
          baselinePickedSummary={leftPickedSummary}
          updatedPickedSummary={rightPickedSummary}
        />
      ) : null}

      {golden !== null ? (
        <CompareGateOutcomeDeltaPanel
          loading={gateOutcomeDeltaState.loading}
          view={gateOutcomeDeltaState.view}
          showEmptyNotLoadFailureHonesty={
            !gateOutcomeDeltaState.loading
            && !gateOutcomeDeltaState.gateOutcomeLoadFailed
            && gateOutcomeDeltaState.gateOutcomeBothMissing
          }
          showNonZeroUnsealedHonesty={
            gateOutcomeDeltaState.view !== null
            && !gateOutcomeDeltaState.gateOutcomeBothMissing
            && ((viewModel.leftSummaryBlockedReason ?? null) !== null
              || (viewModel.rightSummaryBlockedReason ?? null) !== null)
          }
          baselinePickedSummary={leftPickedSummary}
          updatedPickedSummary={rightPickedSummary}
        />
      ) : null}

      {golden !== null ? (
        <ComparePackAssignmentDeltaPanel
          loading={viewModel.governanceDiffState.loading}
          view={packAssignmentDeltaView}
          showEmptyNotLoadFailureHonesty={
            !viewModel.governanceDiffState.loading
            && packAssignmentDeltaView === null
            && viewModel.governanceDiffState.view !== null
          }
          showNonZeroUnsealedHonesty={
            packAssignmentDeltaView !== null
            && ((viewModel.leftSummaryBlockedReason ?? null) !== null
              || (viewModel.rightSummaryBlockedReason ?? null) !== null)
          }
          baselinePickedSummary={leftPickedSummary}
          updatedPickedSummary={rightPickedSummary}
        />
      ) : null}

      {golden !== null ? (
        <CompareExecutionModeDeltaPanel
          view={executionModeDeltaView}
          showOneUnsealedHonesty={
            executionModeDeltaView === null && ((viewModel.leftSummaryBlockedReason ?? null) !== null
              || (viewModel.rightSummaryBlockedReason ?? null) !== null)
          }
          showNonZeroUnsealedHonesty={
            executionModeDeltaView !== null
            && ((viewModel.leftSummaryBlockedReason ?? null) !== null
              || (viewModel.rightSummaryBlockedReason ?? null) !== null)
          }
          baselinePickedSummary={leftPickedSummary}
          updatedPickedSummary={rightPickedSummary}
        />
      ) : null}

      {golden !== null ? (
        <ComparePinToDeskActions baselineRunId={golden.baseRunId} updatedRunId={golden.targetRunId} />
      ) : null}

      {showStaleInputsWarning && (
        <OperatorWarningCallout>
          <strong>Selections no longer match the comparison shown here.</strong>
          <p className={cn("mt-2 text-al-text-primary", OPERATOR_TYPOGRAPHY.body)}>
            The comparison shown reflects{" "}
            <strong>
              {lastComparedPair ? compareRunHeadingLabel(lastComparedPair.left, leftPickedSummary) : ""}
            </strong>{" "}
            →{" "}
            <strong>
              {lastComparedPair ? compareRunHeadingLabel(lastComparedPair.right, rightPickedSummary) : ""}
            </strong>
            . Click <strong>Compare</strong> or <strong>{summarizeCue}</strong> again after fixing selections, or
            restore the previous values.
          </p>
          <p
            className={cn("mt-2 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
            data-testid="compare-results-stale-inputs-not-load-failure"
          >
            {COMPARE_RESULTS_STALE_INPUTS_NOT_LOAD_FAILURE_LINE}
          </p>
          <div className="mt-2">
            <CompareResultsStaleInputsPartialHonesty />
          </div>
          <details
            className={cn("group mt-2 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
            open={staleInputsTechnicalIdsOpen}
            onToggle={(event) => {
              setStaleInputsTechnicalIdsOpen((event.currentTarget as HTMLDetailsElement).open);
            }}
          >
            <summary className={cn("flex cursor-pointer items-center gap-2 font-medium text-al-text-primary marker:content-none [&::-webkit-details-marker]:hidden", OPERATOR_DISCLOSURE_TRIGGER_CLASS)}>
              <DisclosureTriangleIndicator />
              Technical review IDs
            </summary>
            <p className="m-0 mt-1 font-mono">
              {lastComparedPair?.left} → {lastComparedPair?.right}
            </p>
          </details>
        </OperatorWarningCallout>
      )}

      {loading && leftTrim && rightTrim && (
        <OperatorLoadingNotice>
          <strong>Comparing reviews.</strong>
          <p className={cn("mt-2 text-al-text-primary", OPERATOR_TYPOGRAPHY.body)}>
            Comparing reviews — this may take a few seconds.
          </p>
        </OperatorLoadingNotice>
      )}

      {aiLoading && (
        <OperatorLoadingNotice>
          <strong>Requesting AI explanation.</strong>
          <p className={cn("mt-2 text-al-text-primary", OPERATOR_TYPOGRAPHY.body)}>This depends on server LLM configuration.</p>
        </OperatorLoadingNotice>
      )}

      {(legacyCompareBlockedReason !== null || goldenCompareBlockedReason !== null) ? (
        <p
          className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
          data-testid="compare-pair-blocked-aggregate-not-empty-compare"
        >
          {COMPARE_PAIR_BLOCKED_AGGREGATE_NOT_EMPTY_COMPARE_LINE}
        </p>
      ) : null}

      {legacyFailure && (
        <>
          <p className={cn("mb-2 text-al-text-primary", OPERATOR_TYPOGRAPHY.cardTitle)}>
            {legacyCompareBlockedReason ?? "Detailed comparison unavailable."}
          </p>
          {legacyCompareBlockedReason === null ? (
            <OperatorApiProblem failure={legacyFailure} />
          ) : (
            <OperatorWarningCallout>{legacyCompareBlockedReason}</OperatorWarningCallout>
          )}
          <p className={cn("mt-2 text-al-text-primary", OPERATOR_TYPOGRAPHY.body)}>
            {legacyCompareBlockedReason === null
              ? "The structured summary below may still be available while this detailed diff is retried."
              : "Commit both reviews and verify sealed manifest integrity before comparing again."}
          </p>
          <OperatorTryNext>
            {legacyCompareBlockedReason === null ? (
              <>
                Confirm both reviews exist and are in scope (same tenant/project as the shell). Re-pick reviews from{" "}
                <Link className={OPERATOR_LINK.nav} href="/architecture/reviews">Reviews</Link> or review detail, then click <strong>Compare</strong>{" "}
                again. Use the correlation ID in API logs if you escalate.
              </>
            ) : (
              <>
                Open each review detail page and confirm authority lifecycle is <strong>Complete</strong> with a verified sealed manifest.
                Re-run compare after both sides pass export gates.
              </>
            )}
          </OperatorTryNext>
        </>
      )}

      {legacyMalformed && (
        <>
          <OperatorMalformedCallout>
            <strong>Detailed comparison response was not usable.</strong>
            <p className="mt-2">{legacyMalformed}</p>
          </OperatorMalformedCallout>
          <OperatorTryNext>
            Align API and UI versions (<code>GET /version</code>). If the structured summary succeeded below, use that
            section for review while the detailed comparison is investigated.
          </OperatorTryNext>
        </>
      )}

      {goldenFailure && (
        <>
          <p className={cn("mb-2 text-al-text-primary", OPERATOR_TYPOGRAPHY.cardTitle)}>
            {goldenCompareBlockedReason ?? "Review comparison request failed."}
          </p>
          {goldenCompareBlockedReason === null ? (
            <OperatorApiProblem failure={goldenFailure} variant="warning" />
          ) : (
            <OperatorWarningCallout>{goldenCompareBlockedReason}</OperatorWarningCallout>
          )}
          <p className={cn("mt-2 text-al-text-primary", OPERATOR_TYPOGRAPHY.body)}>
            {goldenCompareBlockedReason === null
              ? "The detailed comparison may still have succeeded; check the sections below."
              : "Structured compare is blocked until both reviews pass lifecycle and sealed-manifest gates."}
          </p>
          <OperatorTryNext>
            {goldenCompareBlockedReason === null ? (
              <>
                Verify both reviews have finalized sealed review records in scope. If only the detailed diff is needed for
                now, expand <strong>Review-level diff</strong> after confirming the pair in the summary panel.
              </>
            ) : (
              <>
                Resolve lifecycle or sealed-manifest gaps on the blocked review(s), then click <strong>Compare</strong> again.
              </>
            )}
          </OperatorTryNext>
        </>
      )}

      {goldenMalformed && (
        <>
          <OperatorMalformedCallout>
            <strong>Structured comparison JSON did not match the UI contract.</strong>
            <p className="mt-2">{goldenMalformed}</p>
          </OperatorMalformedCallout>
          <OperatorTryNext>
            Treat this as contract drift — compare deployed API vs UI. The supplementary diff section may still render if
            that response was valid.
          </OperatorTryNext>
        </>
      )}

      {aiFailure && (
        <>
          <p className={cn("mb-2 text-al-text-primary", OPERATOR_TYPOGRAPHY.cardTitle)}>
            {aiCompareBlockedReason ?? "AI explanation request failed."}
          </p>
          {aiCompareBlockedReason === null ? (
            <OperatorApiProblem failure={aiFailure} variant="warning" />
          ) : (
            <OperatorWarningCallout>{aiCompareBlockedReason}</OperatorWarningCallout>
          )}
          {aiCompareBlockedReason !== null ? (
            <p
              className={cn("mt-2 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
              data-testid="compare-ai-explain-blocked-not-empty-narrative"
            >
              {COMPARE_AI_EXPLAIN_BLOCKED_NOT_EMPTY_NARRATIVE_LINE}
            </p>
          ) : null}
          <OperatorTryNext>
            {aiCompareBlockedReason === null ? (
              <>
                AI is optional — use the structured summary and supplementary tables above for the authoritative diff. If this
                should work, check API LLM configuration, quotas, and proxy timeouts, then retry{" "}
                <strong>{summarizeCue}</strong>.
              </>
            ) : (
              <>
                Resolve lifecycle or sealed-manifest gaps on the blocked review(s), then retry{" "}
                <strong>{summarizeCue}</strong>.
              </>
            )}
          </OperatorTryNext>
        </>
      )}

      {aiMalformed && (
        <>
          <OperatorMalformedCallout>
            <strong>AI explanation response was not usable.</strong>
            <p className="mt-2">{aiMalformed}</p>
          </OperatorMalformedCallout>
          <p
            className={cn("mt-2 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
            data-testid="compare-ai-malformed-not-blocked-explain"
          >
            {COMPARE_AI_MALFORMED_NOT_BLOCKED_EXPLAIN_LINE}
          </p>
          <OperatorTryNext>
            Fall back to structured and supplementary compare. Capture the correlation ID and API version if filing a
            defect.
          </OperatorTryNext>
        </>
      )}
    </>
  );
}
