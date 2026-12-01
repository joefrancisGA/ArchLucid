"use client";

import { cn } from "@/lib/utils";
import { RunIdPicker } from "@/components/runs/RunIdPicker";
import { Button } from "@/components/ui/button";
import { WhyDisabledCtaHint } from "@/components/usability/WhyDisabledCtaHint";
import { BUYER_COMPARE_CHANGE_REVIEWS_SUMMARY } from "@/lib/buyer/buyer-polish-copy";
import { OPERATOR_DISCLOSURE_TRIGGER_CLASS, OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import {
  compareChangeReviewsDisclosureHrefFromSearch,
  parseCompareChangeReviewsOpenFromSearch,
} from "@/lib/insights/compare-change-reviews-disclosure-url";
import {
  compareManualReviewIdsDisclosureHrefFromSearch,
  parseCompareManualReviewIdsOpenFromSearch,
} from "@/lib/insights/compare-manual-review-ids-disclosure-url";
import { COMPARE_RUN_PICKERS_REQUIRE_COMMITTED_MANIFESTS } from "@/lib/system-not-job-compare-labeled-envelope-runs";
import { firstWhyDisabledCtaReason, whyDisabledBusy, whyDisabledIncompleteInput } from "@/lib/why-disabled-cta";
import { usePathname, useRouter, useSearchParams } from "next/navigation";
import { useCallback, useEffect, useState } from "react";
import type { RunSummary } from "@/types/authority";
import { ARCHITECTURE_COMPARE_SECOND_SEALED_REVIEW_LINE } from "@/lib/architecture/compare-second-sealed-review-honesty-copy";
import { CompareRunPickersPartialInventoryFootnote } from "@/app/(operator)/insights/compare-two-reviews/_sections/CompareRunPickersPartialInventoryFootnote";
import { CompareRunPickersCorrelationEmptyAndSealPartialHonesty } from "@/app/(operator)/insights/compare-two-reviews/_sections/CompareRunPickersCorrelationEmptyAndSealPartialHonesty";
import { COMPARE_RUN_PICKERS_CORRELATION_EMPTY_AND_SEAL_LINE } from "@/lib/architecture/compare-run-pickers-correlation-empty-and-seal-copy";
import { COMPARE_RUN_PICKERS_SECOND_REVIEW_NOT_SEALED_LINE } from "@/lib/architecture/compare-run-pickers-second-review-not-sealed-copy";
import { CompareRunPickersFirstSelectedSecondEmptyPartialHonesty } from "@/app/(operator)/insights/compare-two-reviews/_sections/CompareRunPickersFirstSelectedSecondEmptyPartialHonesty";
import { COMPARE_RUN_PICKERS_FIRST_SELECTED_SECOND_EMPTY_NOT_LOAD_FAILURE_LINE } from "@/lib/architecture/compare-run-pickers-first-selected-second-empty-not-load-failure-copy";
import { COMPARE_RUN_PICKERS_SAME_REVIEW_NOT_LOAD_FAILURE_LINE } from "@/lib/architecture/compare-run-pickers-same-review-not-load-failure-copy";
import { COMPARE_RUN_PICKER_FINALIZED_DISCIPLINE_LINE } from "@/lib/architecture/compare-run-picker-finalized-discipline-copy";
import { CompareRunPickerFinalizedDiscipline } from "@/app/(operator)/insights/compare-two-reviews/_sections/CompareRunPickerFinalizedDiscipline";
import { CompareRunPickerSealStatusBadge } from "@/app/(operator)/insights/compare-two-reviews/_sections/CompareRunPickerSealStatusBadge";

export type CompareRunPickersSectionProps = {
  leftPickerLabel: string;
  rightPickerLabel: string;
  leftRunId: string;
  rightRunId: string;
  onLeftRunIdChange: (value: string) => void;
  onRightRunIdChange: (value: string) => void;
  leftFootnote: string | null;
  rightFootnote: string | null;
  leftTrim: string;
  rightTrim: string;
  loading: boolean;
  aiLoading: boolean;
  pairAligned: boolean;
  sameCanonicalRunIdsBlocked: boolean;
  onCompare: () => void;
  onSummarizeForSponsor: () => void;
  onLeftRunPicked: (summary: RunSummary | null) => void;
  onRightRunPicked: (summary: RunSummary | null) => void;
  leftSummaryBlockedReason?: string | null;
  rightSummaryBlockedReason?: string | null;
  /** Buyer shell: show review titles in inputs while retaining technical ids for requests. */
  useBuyerFacingRunLabels?: boolean;
  /** Buyer shell: replaces “Summarize for sponsor” with procurement-oriented language. */
  summarizeButtonLabel?: string;
  /** Buyer shell: primary compare action label. */
  compareButtonLabel?: string;
  /** Buyer shell: collapse pickers below results when comparison is on screen. */
  collapseBelowResults?: boolean;
  correlationMetadataEmpty?: boolean;
  leftPickedSummary?: RunSummary | null;
  rightPickedSummary?: RunSummary | null;
};

export function CompareRunPickersSection(props: CompareRunPickersSectionProps) {
  const router = useRouter();
  const pathname = usePathname() ?? "/";
  const searchParams = useSearchParams();
  const architectureId = searchParams?.get("architectureId")?.trim() ?? "";
  const compareChangeReviewsOpenParam = searchParams.get("compareChangeReviewsOpen");
  const compareManualReviewIdsOpenParam = searchParams.get("compareManualReviewIdsOpen");
  const [changeReviewsOpen, setChangeReviewsOpenState] = useState(() =>
    parseCompareChangeReviewsOpenFromSearch(compareChangeReviewsOpenParam),
  );
  const [manualReviewIdsOpen, setManualReviewIdsOpenState] = useState(() =>
    parseCompareManualReviewIdsOpenFromSearch(compareManualReviewIdsOpenParam),
  );

  const syncChangeReviewsOpenToUrl = useCallback(
    (open: boolean) => {
      router.replace(
        compareChangeReviewsDisclosureHrefFromSearch(searchParams.toString(), open, pathname),
        { scroll: false },
      );
    },
    [pathname, router, searchParams],
  );

  const setChangeReviewsOpen = useCallback(
    (open: boolean) => {
      setChangeReviewsOpenState(open);
      syncChangeReviewsOpenToUrl(open);
    },
    [syncChangeReviewsOpenToUrl],
  );

  useEffect(() => {
    setChangeReviewsOpenState(parseCompareChangeReviewsOpenFromSearch(compareChangeReviewsOpenParam));
  }, [compareChangeReviewsOpenParam]);

  const syncManualReviewIdsOpenToUrl = useCallback(
    (open: boolean) => {
      router.replace(
        compareManualReviewIdsDisclosureHrefFromSearch(searchParams.toString(), open, pathname),
        { scroll: false },
      );
    },
    [pathname, router, searchParams],
  );

  const setManualReviewIdsOpen = useCallback(
    (open: boolean) => {
      setManualReviewIdsOpenState(open);
      syncManualReviewIdsOpenToUrl(open);
    },
    [syncManualReviewIdsOpenToUrl],
  );

  useEffect(() => {
    setManualReviewIdsOpenState(parseCompareManualReviewIdsOpenFromSearch(compareManualReviewIdsOpenParam));
  }, [compareManualReviewIdsOpenParam]);

  const {
    leftPickerLabel,
    rightPickerLabel,
    leftRunId,
    rightRunId,
    onLeftRunIdChange,
    onRightRunIdChange,
    leftFootnote,
    rightFootnote,
    leftTrim,
    rightTrim,
    loading,
    aiLoading,
    pairAligned,
    sameCanonicalRunIdsBlocked,
    onCompare,
    onSummarizeForSponsor,
    onLeftRunPicked,
    onRightRunPicked,
    leftSummaryBlockedReason = null,
    rightSummaryBlockedReason = null,
    useBuyerFacingRunLabels = false,
    summarizeButtonLabel = "Summarize for sponsor",
    compareButtonLabel = "Compare two reviews",
    collapseBelowResults = false,
    correlationMetadataEmpty = false,
  } = props;

  const compareActionsDisabled =
    loading ||
    !leftTrim ||
    !rightTrim ||
    sameCanonicalRunIdsBlocked ||
    leftSummaryBlockedReason !== null ||
    rightSummaryBlockedReason !== null;
  const compareDisabledReason = firstWhyDisabledCtaReason([
    loading ? whyDisabledBusy("Comparison") : null,
    !leftTrim || !rightTrim ? whyDisabledIncompleteInput("Choose a baseline and updated review to continue.") : null,
    sameCanonicalRunIdsBlocked
      ? { kind: "prerequisite", message: COMPARE_RUN_PICKERS_SAME_REVIEW_NOT_LOAD_FAILURE_LINE }
      : null,
    leftSummaryBlockedReason !== null
      ? { kind: "prerequisite", message: leftSummaryBlockedReason }
      : null,
    rightSummaryBlockedReason !== null
      ? { kind: "prerequisite", message: rightSummaryBlockedReason }
      : null,
  ]);
  const showSummarizeForSponsor = (pairAligned && !loading) || aiLoading;

  const pickerFields = (
    <>
      <div className="grid gap-3">
        <p className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)} data-testid="compare-review-selection-scope">
          Choose a baseline review and an updated review to compare changes.
        </p>
        <RunIdPicker
          preferAutoPick={false}
          autoFocus
          label={leftPickerLabel}
          placeholder="Choose a baseline review"
          value={leftRunId}
          onChange={onLeftRunIdChange}
          inputId="compare-left-run-id"
          forCompare
          committedOnly={COMPARE_RUN_PICKERS_REQUIRE_COMMITTED_MANIFESTS}
          onRunPicked={onLeftRunPicked}
          useBuyerFacingRunLabels={useBuyerFacingRunLabels}
          architectureId={architectureId.length > 0 ? architectureId : undefined}
        />
        {leftFootnote !== null ? (
          <p className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}>
            <span className="font-medium text-al-text-primary">Showing:</span> {leftFootnote}
          </p>
        ) : null}
        <CompareRunPickerFinalizedDiscipline
          runId={leftRunId}
          pickedSummary={props.leftPickedSummary ?? null}
          testId="compare-run-picker-finalized-discipline-left"
        />
        <CompareRunPickerSealStatusBadge
          runId={leftRunId}
          pickedSummary={props.leftPickedSummary ?? null}
          summaryBlockedReason={leftSummaryBlockedReason}
          testId="compare-run-picker-seal-status-badge-left"
        />
        {leftSummaryBlockedReason !== null ? (
          <p
            role="alert"
            className={cn("m-0 text-rose-700 dark:text-rose-300", OPERATOR_TYPOGRAPHY.helper)}
            data-testid="compare-left-summary-blocked-reason"
          >
            {leftSummaryBlockedReason}
          </p>
        ) : null}
        {leftTrim.length > 0 && rightTrim.length === 0 ? (
          <div className="grid gap-1" data-testid="compare-run-pickers-first-selected-second-empty">
            <p className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)}>
              {COMPARE_RUN_PICKERS_FIRST_SELECTED_SECOND_EMPTY_NOT_LOAD_FAILURE_LINE}
            </p>
            <CompareRunPickersFirstSelectedSecondEmptyPartialHonesty />
          </div>
        ) : null}
        <RunIdPicker
          label="Updated review"
          placeholder="Choose an updated review"
          value={rightRunId}
          onChange={onRightRunIdChange}
          inputId="compare-right-run-id"
          forCompare
          committedOnly={COMPARE_RUN_PICKERS_REQUIRE_COMMITTED_MANIFESTS}
          onRunPicked={onRightRunPicked}
          useBuyerFacingRunLabels={useBuyerFacingRunLabels}
          architectureId={architectureId.length > 0 ? architectureId : undefined}
        />
        {rightFootnote !== null ? (
          <p className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}>
            <span className="font-medium text-al-text-primary">Showing:</span> {rightFootnote}
          </p>
        ) : null}
        <CompareRunPickerFinalizedDiscipline
          runId={rightRunId}
          pickedSummary={props.rightPickedSummary ?? null}
          testId="compare-run-picker-finalized-discipline-right"
        />
        <CompareRunPickerSealStatusBadge
          runId={rightRunId}
          pickedSummary={props.rightPickedSummary ?? null}
          summaryBlockedReason={rightSummaryBlockedReason}
          testId="compare-run-picker-seal-status-badge-right"
        />
        {rightSummaryBlockedReason !== null ? (
          <p
            role="alert"
            className={cn("m-0 text-rose-700 dark:text-rose-300", OPERATOR_TYPOGRAPHY.helper)}
            data-testid="compare-right-summary-blocked-reason"
          >
            {rightSummaryBlockedReason}
          </p>
        ) : null}
        {rightSummaryBlockedReason !== null ? (
          <p
            className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
            data-testid="compare-run-pickers-second-review-not-sealed"
          >
            <span className="font-medium text-al-text-primary">Not sealed:</span> {COMPARE_RUN_PICKERS_SECOND_REVIEW_NOT_SEALED_LINE}
          </p>
        ) : null}
        <details
          className={cn(
            "rounded-md border border-neutral-200 bg-neutral-50/80 px-3 py-2 dark:border-neutral-700 dark:bg-neutral-900/40",
            OPERATOR_TYPOGRAPHY.helper,
          )}
          open={manualReviewIdsOpen}
          onToggle={(event) => {
            setManualReviewIdsOpen((event.currentTarget as HTMLDetailsElement).open);
          }}
        >
          <summary className={cn("cursor-pointer font-medium text-al-text-primary", OPERATOR_DISCLOSURE_TRIGGER_CLASS)}>
            Advanced: enter review IDs manually
          </summary>
          <p className={cn("mt-2 m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}>
            Type or paste a sealed review ID in either field above when the review is not in the recent list. Compare
            lists committed manifests only — rehearsal-stamped envelope runs and Career seals both qualify.
          </p>
        </details>
        {sameCanonicalRunIdsBlocked ? (
          <p
            role="alert"
            className={cn(
              "m-0 rounded-md border border-amber-600/40 bg-al-surface-raised px-3 py-2 text-al-text-primary dark:border-amber-700/50",
              OPERATOR_TYPOGRAPHY.body,
            )}
            data-testid="compare-run-pickers-same-review-not-load-failure"
          >
            {COMPARE_RUN_PICKERS_SAME_REVIEW_NOT_LOAD_FAILURE_LINE} Choose a different prior or later review to compare.
          </p>
        ) : null}
        <div className="flex flex-wrap items-center gap-3">
          <Button
            type="button"
            variant="primary"
            data-testid="compare-submit-button"
            onClick={() => void onCompare()}
            disabled={compareActionsDisabled}
          >
            {loading ? "Comparing…" : compareButtonLabel}
          </Button>
          {showSummarizeForSponsor ? (
            <Button
              type="button"
              variant="secondary"
              onClick={() => void onSummarizeForSponsor()}
              disabled={aiLoading}
            >
              {aiLoading ? "Summarizing…" : summarizeButtonLabel}
            </Button>
          ) : null}
        </div>
        <WhyDisabledCtaHint reason={compareActionsDisabled ? compareDisabledReason : null} />
        {correlationMetadataEmpty ? (
          <div className="grid gap-1">
            <p
              className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)}
              data-testid="compare-run-pickers-correlation-empty-and-seal"
            >
              {COMPARE_RUN_PICKERS_CORRELATION_EMPTY_AND_SEAL_LINE}
            </p>
            <CompareRunPickersCorrelationEmptyAndSealPartialHonesty />
            {props.leftPickedSummary !== null && props.leftPickedSummary !== undefined ? (
              <CompareRunPickerSealStatusBadge
                runId={leftRunId}
                pickedSummary={props.leftPickedSummary}
                summaryBlockedReason={leftSummaryBlockedReason}
                testId="compare-run-picker-seal-status-badge-correlation-left"
              />
            ) : null}
            {props.rightPickedSummary !== null && props.rightPickedSummary !== undefined ? (
              <CompareRunPickerSealStatusBadge
                runId={rightRunId}
                pickedSummary={props.rightPickedSummary}
                summaryBlockedReason={rightSummaryBlockedReason}
                testId="compare-run-picker-seal-status-badge-correlation-right"
              />
            ) : null}
          </div>
        ) : null}
        <p className={cn("m-0", OPERATOR_TYPOGRAPHY.helper)} data-testid="compare-run-pickers-second-seal-footnote">
          {ARCHITECTURE_COMPARE_SECOND_SEALED_REVIEW_LINE}
        </p>
        <CompareRunPickersPartialInventoryFootnote />
      </div>
    </>
  );

  return (
    <section
      className={cn("scroll-mt-8 space-y-4", collapseBelowResults && "order-2")}
      aria-label={collapseBelowResults ? "Change compared reviews" : "Select reviews to compare"}
    >
      {collapseBelowResults ? (
        <details
          className="rounded-lg border border-neutral-200 bg-neutral-50/50 px-3 py-2 dark:border-neutral-700 dark:bg-neutral-900/30"
          open={changeReviewsOpen}
          onToggle={(event) => {
            setChangeReviewsOpen((event.currentTarget as HTMLDetailsElement).open);
          }}
        >
          <summary className={cn("cursor-pointer text-al-text-primary", OPERATOR_DISCLOSURE_TRIGGER_CLASS)}>
            {BUYER_COMPARE_CHANGE_REVIEWS_SUMMARY}
          </summary>
          <p
            className={cn("m-0 mt-2", OPERATOR_TYPOGRAPHY.helper)}
            data-testid="compare-change-reviews-collapsed-seal-footnote"
          >
            {ARCHITECTURE_COMPARE_SECOND_SEALED_REVIEW_LINE}
          </p>
          {props.leftPickedSummary !== null || props.rightPickedSummary !== null ? (
            <p
              className={cn("m-0 mt-2", OPERATOR_TYPOGRAPHY.helper)}
              data-testid="compare-change-reviews-collapsed-finalized-discipline"
            >
              {COMPARE_RUN_PICKER_FINALIZED_DISCIPLINE_LINE}
            </p>
          ) : null}
          <div className="mt-3 space-y-4">{pickerFields}</div>
        </details>
      ) : (
        pickerFields
      )}
    </section>
  );
}
