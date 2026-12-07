"use client";

import { useMemo } from "react";

import { useScopedNextReviewRuns } from "@/hooks/use-scoped-next-review-runs";
import { buyerFacingReviewTitleFromSummary } from "@/lib/buyer/buyer-facing-review-title";
import { resolveNextRunsListRow } from "@/lib/resolve-next-runs-list-row";

import {
  SponsorRoiDashboardNextReviewFooter,
  sponsorRoiDashboardNextReviewHref,
} from "./SponsorRoiDashboardNextReviewFooter";

export type SponsorRoiDashboardNextReviewFooterClientProps = {
  readonly runId: string;
};

/** Loads reviews list context and renders the next-review sponsor dashboard footer when available. */
export function SponsorRoiDashboardNextReviewFooterClient(
  props: SponsorRoiDashboardNextReviewFooterClientProps,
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
      href: sponsorRoiDashboardNextReviewHref(target.runId),
    };
  }, [props.runId, runs]);

  if (nextReview === null) {
    return null;
  }

  return <SponsorRoiDashboardNextReviewFooter target={nextReview} />;
}
