"use client";

import { cn } from "@/lib/utils";
import { COMPARE_VERDICT_PIPELINE_INCOMPLETE_NOT_LOAD_FAILURE_LINE } from "@/lib/architecture/compare-verdict-pipeline-incomplete-not-load-failure-copy";
import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import type { RunSummary } from "@/types/authority";

function isPipelineIncomplete(summary: RunSummary | null | undefined): boolean {
  if (summary === null || summary === undefined) {
    return false;
  }

  const phase = summary.authorityLifecyclePhase;

  if (phase === undefined || phase === null || phase === "Complete") {
    return false;
  }

  return true;
}

export type CompareVerdictPipelineIncompleteHonestyProps = {
  baselinePickedSummary?: RunSummary | null;
  updatedPickedSummary?: RunSummary | null;
};

export function CompareVerdictPipelineIncompleteHonesty(
  props: CompareVerdictPipelineIncompleteHonestyProps,
): React.JSX.Element | null {
  if (!isPipelineIncomplete(props.baselinePickedSummary) && !isPipelineIncomplete(props.updatedPickedSummary)) {
    return null;
  }

  return (
    <p
      className={cn("m-0 mt-2 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
      data-testid="compare-verdict-pipeline-incomplete-not-load-failure"
    >
      {COMPARE_VERDICT_PIPELINE_INCOMPLETE_NOT_LOAD_FAILURE_LINE}
    </p>
  );
}