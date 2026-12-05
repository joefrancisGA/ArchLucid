"use client";

import { useMemo } from "react";

import { AlertRulesNextReviewFooter, alertRulesNextReviewHref } from "@/components/alerts/AlertRulesNextReviewFooter";
import { useScopedNextReviewRuns } from "@/hooks/use-scoped-next-review-runs";
import { buyerFacingReviewTitleFromSummary } from "@/lib/buyer/buyer-facing-review-title";
import { resolveNextRunsListRow } from "@/lib/resolve-next-runs-list-row";

export type AlertRulesNextReviewFooterClientProps = {
  readonly runId: string;
};

export function AlertRulesNextReviewFooterClient(
  props: AlertRulesNextReviewFooterClientProps,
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
      href: alertRulesNextReviewHref(target.runId),
    };
  }, [props.runId, runs]);

  if (nextReview === null) {
    return null;
  }

  return <AlertRulesNextReviewFooter target={nextReview} />;
}
