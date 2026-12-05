"use client";

import { useMemo } from "react";

import { useScopedNextReviewRuns } from "@/hooks/use-scoped-next-review-runs";
import { buyerFacingReviewTitleFromSummary } from "@/lib/buyer/buyer-facing-review-title";
import { evidenceGraphHref } from "@/lib/evidence-graph-route";
import { resolveNextRunsListRow } from "@/lib/resolve-next-runs-list-row";

import { EvidenceGraphNextReviewFooter } from "./EvidenceGraphNextReviewFooter";

export type EvidenceGraphNextReviewFooterClientProps = {
  readonly runId: string;
};

/** Loads reviews list context and renders the next-review evidence graph footer when available. */
export function EvidenceGraphNextReviewFooterClient(
  props: EvidenceGraphNextReviewFooterClientProps,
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
      href: evidenceGraphHref({ runId: target.runId }),
    };
  }, [props.runId, runs]);

  if (nextReview === null) {
    return null;
  }

  return <EvidenceGraphNextReviewFooter target={nextReview} />;
}
