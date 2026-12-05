"use client";

import { useMemo } from "react";

import { useScopedNextReviewRuns } from "@/hooks/use-scoped-next-review-runs";
import { buyerFacingReviewTitleFromSummary } from "@/lib/buyer/buyer-facing-review-title";
import { resolveNextRunsListRow } from "@/lib/resolve-next-runs-list-row";

import {
  RiskExceptionsNextReviewFooter,
  riskExceptionsNextReviewHref,
} from "./RiskExceptionsNextReviewFooter";

export type RiskExceptionsNextReviewFooterClientProps = {
  readonly runId: string;
};

/** Loads reviews list context and renders the next-review risk exceptions footer when available. */
export function RiskExceptionsNextReviewFooterClient(
  props: RiskExceptionsNextReviewFooterClientProps,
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
      href: riskExceptionsNextReviewHref(target.runId),
    };
  }, [props.runId, runs]);

  if (nextReview === null) {
    return null;
  }

  return <RiskExceptionsNextReviewFooter target={nextReview} />;
}
