"use client";

import { useMemo } from "react";

import { useScopedNextReviewRuns } from "@/hooks/use-scoped-next-review-runs";
import { buyerFacingReviewTitleFromSummary } from "@/lib/buyer/buyer-facing-review-title";
import { usePolicyPacksHubPath } from "@/lib/product-line/use-policy-packs-hub-path";
import { resolveNextRunsListRow } from "@/lib/resolve-next-runs-list-row";

import { PolicyPacksNextReviewFooter, policyPacksNextReviewHref } from "./PolicyPacksNextReviewFooter";

export type PolicyPacksNextReviewFooterClientProps = {
  readonly runId: string;
};

export function PolicyPacksNextReviewFooterClient(
  props: PolicyPacksNextReviewFooterClientProps,
): React.JSX.Element | null {
  const policyPacksHubPath = usePolicyPacksHubPath();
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
      href: policyPacksNextReviewHref(target.runId, policyPacksHubPath),
    };
  }, [policyPacksHubPath, props.runId, runs]);

  if (nextReview === null) {
    return null;
  }

  return <PolicyPacksNextReviewFooter target={nextReview} />;
}
