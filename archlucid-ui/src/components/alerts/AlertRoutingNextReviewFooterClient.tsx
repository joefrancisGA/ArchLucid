"use client";

import { useMemo } from "react";

import { AlertRoutingNextReviewFooter, alertRoutingNextReviewHref } from "@/components/alerts/AlertRoutingNextReviewFooter";
import { useScopedNextReviewRuns } from "@/hooks/use-scoped-next-review-runs";
import { buyerFacingReviewTitleFromSummary } from "@/lib/buyer/buyer-facing-review-title";
import { resolveNextRunsListRow } from "@/lib/resolve-next-runs-list-row";

export type AlertRoutingNextReviewFooterClientProps = {
  readonly runId: string;
};

export function AlertRoutingNextReviewFooterClient(
  props: AlertRoutingNextReviewFooterClientProps,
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
      href: alertRoutingNextReviewHref(target.runId),
    };
  }, [props.runId, runs]);

  if (nextReview === null) {
    return null;
  }

  return <AlertRoutingNextReviewFooter target={nextReview} />;
}
