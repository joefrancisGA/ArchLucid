"use client";

import { useEffect, useRef } from "react";

import { AskRunIdPicker } from "@/components/AskRunIdPicker";
import { useWorkspaceActiveRun } from "@/components/WorkspaceActiveRunContext";
import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { cn } from "@/lib/utils";

export type SignedRecordsListPickReviewBeforeFilteringStripProps = {
  readonly selectedReviewId: string;
  readonly onSelectReview: (reviewId: string) => void;
};

/** Review picker shown before filtering signed records without a scoped review. */
export function SignedRecordsListPickReviewBeforeFilteringStrip(
  props: SignedRecordsListPickReviewBeforeFilteringStripProps,
): React.JSX.Element {
  const workspaceRun = useWorkspaceActiveRun();
  const workspaceRunId = (workspaceRun?.activeRunId ?? "").trim();
  const pickerValue =
    props.selectedReviewId.trim().length > 0
      ? props.selectedReviewId
      : workspaceRunId.length > 0
        ? workspaceRunId
        : "";

  const onSelectReviewRef = useRef(props.onSelectReview);
  onSelectReviewRef.current = props.onSelectReview;
  const autoPickedWorkspaceRunIdRef = useRef<string | null>(null);

  useEffect(() => {
    if (props.selectedReviewId.trim().length > 0) {
      return;
    }

    if (workspaceRunId.length === 0) {
      autoPickedWorkspaceRunIdRef.current = null;
      return;
    }

    if (autoPickedWorkspaceRunIdRef.current === workspaceRunId) {
      return;
    }

    autoPickedWorkspaceRunIdRef.current = workspaceRunId;
    onSelectReviewRef.current(workspaceRunId);
  }, [props.selectedReviewId, workspaceRunId]);

  return (
    <section
      aria-labelledby="signed-records-list-pick-review-before-filtering-heading"
      className="rounded-lg border border-neutral-200 bg-al-surface-raised px-4 py-3 dark:border-neutral-800"
      data-testid="signed-records-list-pick-review-before-filtering-strip"
    >
      <h2
        id="signed-records-list-pick-review-before-filtering-heading"
        className={cn("m-0 font-medium text-al-text-primary", OPERATOR_TYPOGRAPHY.body)}
      >
        Pick a review before filtering
      </h2>
      <p className={cn("m-0 mt-1 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}>
        Scope the signed records list to one architecture package before searching or filtering integrity status.
      </p>
      <div className="mt-3 min-w-[16rem] max-w-xl">
        <AskRunIdPicker
          value={pickerValue}
          onChange={(value) => {
            if (value.trim().length > 0) {
              props.onSelectReview(value.trim());
            }
          }}
          selectedThreadId=""
          committedOnly
          preferAutoPick={false}
          autoSelectSyntheticSample={false}
          label="Architecture package"
          fieldId="signed-records-list-pick-review-before-filtering"
          hideFieldHelper
        />
      </div>
    </section>
  );
}
