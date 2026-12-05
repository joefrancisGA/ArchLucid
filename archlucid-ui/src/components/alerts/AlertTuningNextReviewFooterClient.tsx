"use client";

import { useMemo } from "react";

import { useScopedNextReviewRuns } from "@/hooks/use-scoped-next-review-runs";
import { buyerFacingReviewTitleFromSummary } from "@/lib/buyer/buyer-facing-review-title";
import { resolveNextRunsListRow } from "@/lib/resolve-next-runs-list-row";

import { AlertTuningNextReviewFooter, alertTuningNextReviewHref } from "./AlertTuningNextReviewFooter";

export type AlertTuningNextReviewFooterClientProps = {
  readonly runId: string;
};

/** Loads reviews list context and renders the next-review alert tuning footer when available. */
export function AlertTuningNextReviewFooterClient(
  props: AlertTuningNextReviewFooterClientProps,
): React.JSX.Element | null {
  const runs = useScopedNextReviewRuns(props.runId);

  const nextReview = useMemo(() => {
    const target = resolveNextRunsListRow(runs, props.runId);

    if (target === null) {
      return null;
    }

    const match = runs.find((run) => run.runId === target.runId);
    const reviewTitle =
      match !== undefined ? buyerFacingReviewTitleFromSummary(match) : target.reviewTitle;

    return {
      runId: target.runId,
      reviewTitle,
      href: alertTuningNextReviewHref(target.runId),
    };
  }, [props.runId, runs]);

  if (nextReview === null) {
    return null;
  }

  return <AlertTuningNextReviewFooter target={nextReview} />;
}
