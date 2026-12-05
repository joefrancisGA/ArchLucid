"use client";

import { useMemo } from "react";

import { useScopedNextReviewRuns } from "@/hooks/use-scoped-next-review-runs";
import { buyerFacingReviewTitleFromSummary } from "@/lib/buyer/buyer-facing-review-title";
import { resolveNextRunsListRow } from "@/lib/resolve-next-runs-list-row";

import { SearchNextReviewFooter } from "./SearchNextReviewFooter";

export type SearchNextReviewFooterClientProps = {
  readonly runId: string;
  readonly query: string;
};

function searchReviewEvidenceHref(runId: string, query: string): string {
  const params = new URLSearchParams();
  params.set("runId", runId);
  const trimmedQuery = query.trim();

  if (trimmedQuery.length > 0) {
    params.set("q", trimmedQuery);
  }

  return `/insights/search-review-evidence?${params.toString()}`;
}

/** Loads reviews list context and renders the next-review search footer when available. */
export function SearchNextReviewFooterClient(
  props: SearchNextReviewFooterClientProps,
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
      href: searchReviewEvidenceHref(target.runId, props.query),
    };
  }, [props.query, props.runId, runs]);

  if (nextReview === null) {
    return null;
  }

  return <SearchNextReviewFooter target={nextReview} />;
}
