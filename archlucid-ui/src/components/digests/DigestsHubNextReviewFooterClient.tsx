"use client";

import { useMemo } from "react";

import { useScopedNextReviewRuns } from "@/hooks/use-scoped-next-review-runs";
import { buyerFacingReviewTitleFromSummary } from "@/lib/buyer/buyer-facing-review-title";
import type { DigestsHubTabId } from "@/lib/digests-hub-tab";
import { resolveNextRunsListRow } from "@/lib/resolve-next-runs-list-row";

import {
  DigestsHubNextReviewFooter,
  digestsHubNextReviewHref,
} from "./DigestsHubNextReviewFooter";

export type DigestsHubNextReviewFooterClientProps = {
  readonly runId: string;
  readonly tab: DigestsHubTabId;
  readonly title: string;
  readonly actionLabel: string;
  readonly ariaLabel: string;
  readonly testIdPrefix: string;
};

/** Loads reviews list context and renders a digests hub next-review footer when available. */
export function DigestsHubNextReviewFooterClient(
  props: DigestsHubNextReviewFooterClientProps,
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
      href: digestsHubNextReviewHref(props.tab, target.runId),
    };
  }, [props.runId, props.tab, runs]);

  if (nextReview === null) {
    return null;
  }

  return (
    <DigestsHubNextReviewFooter
      target={nextReview}
      tab={props.tab}
      title={props.title}
      actionLabel={props.actionLabel}
      ariaLabel={props.ariaLabel}
      testIdPrefix={props.testIdPrefix}
    />
  );
}
