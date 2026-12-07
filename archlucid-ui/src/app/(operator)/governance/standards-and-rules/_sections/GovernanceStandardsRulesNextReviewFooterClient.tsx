"use client";

import { useMemo } from "react";

import { useProductLine } from "@/components/product-line/ProductLineProvider";
import { useScopedNextReviewRuns } from "@/hooks/use-scoped-next-review-runs";
import { buyerFacingReviewTitleFromSummary } from "@/lib/buyer/buyer-facing-review-title";
import { standardsAndRulesPathForProductLine } from "@/lib/product-line/securenow-compliance-routes";
import { resolveNextRunsListRow } from "@/lib/resolve-next-runs-list-row";

import {
  GovernanceStandardsRulesNextReviewFooter,
  standardsRulesNextReviewHref,
} from "./GovernanceStandardsRulesNextReviewFooter";

export type GovernanceStandardsRulesNextReviewFooterClientProps = {
  readonly runId: string;
};

/** Loads reviews list context and renders the next-review standards footer when available. */
export function GovernanceStandardsRulesNextReviewFooterClient(
  props: GovernanceStandardsRulesNextReviewFooterClientProps,
): React.JSX.Element | null {
  const { productLine } = useProductLine();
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
      href: standardsRulesNextReviewHref(target.runId, standardsAndRulesPathForProductLine(productLine)),
    };
  }, [productLine, props.runId, runs]);

  if (nextReview === null) {
    return null;
  }

  return <GovernanceStandardsRulesNextReviewFooter target={nextReview} />;
}