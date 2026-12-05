"use client";

import { ScopedInsightReviewList } from "@/components/insights/ScopedInsightReviewList";
import { compareRunIdsAreSameAfterDemoCanonicalization } from "@/lib/compare-url-query-params";
import { resolveNextRunsListRow } from "@/lib/resolve-next-runs-list-row";

import { CompareNextReviewFooter, compareNextReviewHref } from "./CompareNextReviewFooter";

export type CompareNextReviewFooterClientProps = {
  readonly priorRunId: string;
  readonly laterRunId: string;
};

/** Loads reviews list context and renders the next-review compare footer when available. */
export function CompareNextReviewFooterClient(
  props: CompareNextReviewFooterClientProps,
): React.JSX.Element | null {
  const priorRunId = props.priorRunId.trim();
  const anchorRunId = props.laterRunId.trim() || priorRunId;

  return (
    <ScopedInsightReviewList anchorRunId={anchorRunId}>
      {(runs) => {
        // Keep the anchor for ordering even if only the baseline has been picked.
        const eligible = runs.filter((run) =>
          run.runId === anchorRunId || !compareRunIdsAreSameAfterDemoCanonicalization(priorRunId, run.runId),
        );
        const target = resolveNextRunsListRow(eligible, anchorRunId);
        return target === null
          ? null
          : <CompareNextReviewFooter target={{ ...target, href: compareNextReviewHref(priorRunId, target.runId) }} />;
      }}
    </ScopedInsightReviewList>
  );
}
