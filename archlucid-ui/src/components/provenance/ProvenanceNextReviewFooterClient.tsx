"use client";

import { useMemo } from "react";

import { useScopedNextReviewRuns } from "@/hooks/use-scoped-next-review-runs";
import { buyerFacingReviewTitleFromSummary } from "@/lib/buyer/buyer-facing-review-title";
import { resolveLibReviewProvenanceHref } from "@/lib/architecture/lib-open-review-href";
import { resolveNextRunsListRow } from "@/lib/resolve-next-runs-list-row";

import { ProvenanceNextReviewFooter } from "./ProvenanceNextReviewFooter";

export type ProvenanceNextReviewFooterClientProps = {
  readonly runId: string;
};

/** Loads reviews list context and renders the next-review provenance footer when available. */
export function ProvenanceNextReviewFooterClient(
  props: ProvenanceNextReviewFooterClientProps,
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
      href: resolveLibReviewProvenanceHref(target.runId),
    };
  }, [props.runId, runs]);

  if (nextReview === null) {
    return null;
  }

  return <ProvenanceNextReviewFooter target={nextReview} />;
}
