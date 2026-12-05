"use client";

import { ScopedInsightReviewList } from "@/components/insights/ScopedInsightReviewList";
import { resolveNextRunsListRow } from "@/lib/resolve-next-runs-list-row";

import { AskNextReviewFooter, askNextReviewHref } from "./AskNextReviewFooter";

export type AskNextReviewFooterClientProps = {
  readonly runId: string;
};

/** Loads reviews list context and renders the next-review ask footer when available. */
export function AskNextReviewFooterClient(props: AskNextReviewFooterClientProps): React.JSX.Element | null {
  const runId = props.runId.trim();

  return (
    <ScopedInsightReviewList anchorRunId={runId}>
      {(runs) => {
        const target = resolveNextRunsListRow(runs, runId);
        return target === null
          ? null
          : <AskNextReviewFooter target={{ ...target, href: askNextReviewHref(target.runId) }} />;
      }}
    </ScopedInsightReviewList>
  );
}
