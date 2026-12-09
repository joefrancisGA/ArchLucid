"use client";

import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { cn } from "@/lib/utils";

type FindingInspectConditionalRiskSuppressionCalloutProps = {
  readonly findingSuppressed: boolean;
  readonly lifecycleOutcomeWire?: string | null;
};

export function FindingInspectConditionalRiskSuppressionCallout({
  findingSuppressed,
  lifecycleOutcomeWire,
}: FindingInspectConditionalRiskSuppressionCalloutProps) {
  if (!findingSuppressed)
    return null;

  const outcomeLabel = lifecycleOutcomeWire?.trim().length
    ? lifecycleOutcomeWire
    : "covered";

  return (
    <p
      className={cn("m-0 rounded-md border border-amber-200 bg-amber-50 px-3 py-2 text-amber-950 dark:border-amber-900 dark:bg-amber-950/40 dark:text-amber-100", OPERATOR_TYPOGRAPHY.helper)}
      data-testid="finding-inspect-conditional-suppression-callout"
      role="status"
    >
      Conditional risk acceptance lifecycle outcome <strong>{outcomeLabel}</strong> suppresses disposition pressure on
      this finding until coverage ends or you record remediated / rejected as not applicable.
    </p>
  );
}