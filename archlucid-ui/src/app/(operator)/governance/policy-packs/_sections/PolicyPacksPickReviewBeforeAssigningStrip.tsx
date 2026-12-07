"use client";

import { useEffect, useRef } from "react";

import { AskRunIdPicker } from "@/components/AskRunIdPicker";
import { useWorkspaceActiveRun } from "@/components/WorkspaceActiveRunContext";
import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { cn } from "@/lib/utils";

export type PolicyPacksPickReviewBeforeAssigningStripProps = {
  readonly selectedReviewId: string;
  readonly onSelectReview: (reviewId: string) => void;
};

/** Review picker shown before assigning policy packs without a scoped review. */
export function PolicyPacksPickReviewBeforeAssigningStrip(
  props: PolicyPacksPickReviewBeforeAssigningStripProps,
): React.JSX.Element {
  const workspaceRun = useWorkspaceActiveRun();
  const workspaceRunId = (workspaceRun?.activeRunId ?? "").trim();
  const pickerValue = props.selectedReviewId.trim();
  const workspaceAutoSelectConsumedRef = useRef(false);

  useEffect(() => {
    if (props.selectedReviewId.trim().length > 0) {
      return;
    }

    if (workspaceRunId.length === 0) {
      return;
    }

    if (workspaceAutoSelectConsumedRef.current) {
      return;
    }

    workspaceAutoSelectConsumedRef.current = true;
    props.onSelectReview(workspaceRunId);
  }, [props.onSelectReview, props.selectedReviewId, workspaceRunId]);

  return (
    <section
      aria-labelledby="policy-packs-pick-review-before-assigning-heading"
      className="mb-4 rounded-lg border border-neutral-200 bg-al-surface-raised px-4 py-3 dark:border-neutral-800"
      data-testid="policy-packs-pick-review-before-assigning-strip"
    >
      <h2
        id="policy-packs-pick-review-before-assigning-heading"
        className={cn("m-0 font-medium text-al-text-primary", OPERATOR_TYPOGRAPHY.body)}
      >
        Pick a review before assigning
      </h2>
      <p className={cn("m-0 mt-1 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}>
        Policy pack assignments should align with a finalized architecture review so governance scope stays traceable.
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
          fieldId="policy-packs-pick-review-before-assigning"
          hideFieldHelper
        />
      </div>
    </section>
  );
}
