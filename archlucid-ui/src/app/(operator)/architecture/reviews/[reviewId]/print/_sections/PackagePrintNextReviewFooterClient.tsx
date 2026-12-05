"use client";

import { useMemo } from "react";

import { useScopedNextReviewRuns } from "@/hooks/use-scoped-next-review-runs";
import { buyerFacingReviewTitleFromSummary } from "@/lib/buyer/buyer-facing-review-title";
import { resolveWorkingReviewChildSuffixHref } from "@/lib/architecture/working-review-child-suffix-href";
import { resolveNextRunsListRow } from "@/lib/resolve-next-runs-list-row";

import { PackagePrintNextReviewFooter } from "./PackagePrintNextReviewFooter";

export type PackagePrintNextReviewFooterClientProps = {
  readonly runId: string;
};

/** Loads reviews list context and renders the next-review print footer when available. */
export function PackagePrintNextReviewFooterClient(
  props: PackagePrintNextReviewFooterClientProps,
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
      href: resolveWorkingReviewChildSuffixHref(target.runId, "print"),
    };
  }, [props.runId, runs]);

  if (nextReview === null) {
    return null;
  }

  return <PackagePrintNextReviewFooter target={nextReview} />;
}
