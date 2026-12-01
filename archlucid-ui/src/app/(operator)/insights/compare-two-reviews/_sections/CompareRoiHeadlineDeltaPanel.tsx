"use client";

import { cn } from "@/lib/utils";

import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import {
  COMPARE_ROI_NO_ESTIMATED_SAVINGS_LABEL,
  type CompareRoiHeadlineDeltaView,
} from "@/lib/review-quality/compare-roi-headline-delta";
import { COMPARE_ROI_HEADLINE_ZERO_ESTIMATES_ONE_UNSEALED_NOT_LOAD_FAILURE_LINE } from "@/lib/architecture/compare-roi-headline-zero-estimates-one-unsealed-not-load-failure-copy";
import { COMPARE_ROI_HEADLINE_NONZERO_ESTIMATES_ONE_UNSEALED_NOT_LOAD_FAILURE_LINE } from "@/lib/architecture/compare-roi-headline-nonzero-estimates-one-unsealed-not-load-failure-copy";
import { CompareRoiHeadlineZeroEstimatesOneUnsealedPartialHonesty } from "@/app/(operator)/insights/compare-two-reviews/_sections/CompareRoiHeadlineZeroEstimatesOneUnsealedPartialHonesty";
import { CompareVerdictPipelineIncompleteHonesty } from "@/app/(operator)/insights/compare-two-reviews/_sections/CompareVerdictPipelineIncompleteHonesty";
import type { RunSummary } from "@/types/authority";

export type CompareRoiHeadlineDeltaPanelProps = {
  readonly view: CompareRoiHeadlineDeltaView | null;
  readonly loading?: boolean;
  readonly showZeroEstimatesUnsealedHonesty?: boolean;
  readonly showNonZeroEstimatesUnsealedHonesty?: boolean;
  readonly baselinePickedSummary?: RunSummary | null;
  readonly updatedPickedSummary?: RunSummary | null;
};

/** Compare-two-reviews run-level estimated USD with disposition-aware non-summing honesty. */
export function CompareRoiHeadlineDeltaPanel(
  props: CompareRoiHeadlineDeltaPanelProps,
): React.JSX.Element | null {
  if (props.loading) {
    return (
      <section
        className="rounded-md border border-neutral-200 bg-neutral-50 p-4 dark:border-neutral-800 dark:bg-neutral-950"
        data-testid="compare-roi-headline-delta-loading"
      >
        <p className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}>
          Loading run-level sponsor ROI estimates…
        </p>
      </section>
    );
  }

  if (props.view === null) {
    if (!props.showZeroEstimatesUnsealedHonesty) {
      return null;
    }
    return (
      <section
        className="rounded-md border border-neutral-200 bg-neutral-50 p-4 dark:border-neutral-800 dark:bg-neutral-950"
        data-testid="compare-roi-headline-zero-estimates-one-unsealed"
      >
        <p className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}>
          {COMPARE_ROI_HEADLINE_ZERO_ESTIMATES_ONE_UNSEALED_NOT_LOAD_FAILURE_LINE}
        </p>
        <div className="mt-2">
          <CompareRoiHeadlineZeroEstimatesOneUnsealedPartialHonesty />
        </div>
        <CompareVerdictPipelineIncompleteHonesty
          baselinePickedSummary={props.baselinePickedSummary}
          updatedPickedSummary={props.updatedPickedSummary}
        />
      </section>
    );
  }

  const { baseline, target, nonSummingLine } = props.view;

  return (
    <section
      className="rounded-md border border-neutral-200 bg-neutral-50 p-4 dark:border-neutral-800 dark:bg-neutral-950"
      data-testid="compare-roi-headline-delta-panel"
      aria-labelledby="compare-roi-headline-delta-heading"
    >
      <h2
        id="compare-roi-headline-delta-heading"
        className={cn("m-0 text-al-text-primary", OPERATOR_TYPOGRAPHY.cardTitle)}
      >
        Run-level sponsor ROI delta
      </h2>
      <p className={cn("m-0 mt-2 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}>
        Estimated USD per review from server findings — not a portfolio rollup sum.
      </p>
      <dl className="m-0 mt-3 grid gap-3 sm:grid-cols-2">
        {[baseline, target].map((side) => (
          <div
            key={side.label}
            className="rounded-md border border-neutral-200 p-3 dark:border-neutral-800"
            data-testid={`compare-roi-headline-${side.label.toLowerCase().replace(/\s+/g, "-")}`}
          >
            <dt className={cn("text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}>{side.label}</dt>
            <dd className={cn("m-0 mt-1 font-medium text-al-text-primary", OPERATOR_TYPOGRAPHY.body)}>
              {side.savingsLabel ?? COMPARE_ROI_NO_ESTIMATED_SAVINGS_LABEL}
            </dd>
            {side.basisFootnote !== null ? (
              <dd className={cn("m-0 mt-1 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}>
                {side.basisFootnote}
              </dd>
            ) : null}
          </div>
        ))}
      </dl>
      <p
        className={cn("m-0 mt-3 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
        data-testid="compare-roi-headline-non-summing-line"
      >
        {nonSummingLine}
      </p>
      {props.showNonZeroEstimatesUnsealedHonesty ? (
        <p
          className={cn("m-0 mt-3 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
          data-testid="compare-roi-headline-nonzero-estimates-one-unsealed-not-load-failure"
        >
          {COMPARE_ROI_HEADLINE_NONZERO_ESTIMATES_ONE_UNSEALED_NOT_LOAD_FAILURE_LINE}
        </p>
      ) : null}
      <CompareVerdictPipelineIncompleteHonesty
        baselinePickedSummary={props.baselinePickedSummary}
        updatedPickedSummary={props.updatedPickedSummary}
      />
    </section>
  );
}
