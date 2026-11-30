"use client";

import { cn } from "@/lib/utils";
import { COMPARE_RUN_PICKER_FINALIZED_DISCIPLINE_LINE } from "@/lib/architecture/compare-run-picker-finalized-discipline-copy";
import { canonicalizeDemoRunId } from "@/lib/demo-run-canonical";
import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { authorityLifecyclePhaseLabel } from "@/lib/runs/authority-lifecycle-commit-block";
import type { RunSummary } from "@/types/authority";

export type CompareRunPickerFinalizedDisciplineProps = {
  runId: string;
  pickedSummary: RunSummary | null;
  testId: string;
};

export function CompareRunPickerFinalizedDiscipline(props: CompareRunPickerFinalizedDisciplineProps): React.JSX.Element | null {
  const trimmed = props.runId.trim();

  if (trimmed.length === 0 || props.pickedSummary === null) {
    return null;
  }

  const pickedId = props.pickedSummary.runId.trim();

  if (canonicalizeDemoRunId(pickedId).toLowerCase() !== canonicalizeDemoRunId(trimmed).toLowerCase()) {
    return null;
  }

  const phaseLabel = authorityLifecyclePhaseLabel(props.pickedSummary.authorityLifecyclePhase);

  return (
    <p
      className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
      data-testid={props.testId}
    >
      {phaseLabel !== null ? (
        <span className="font-medium text-al-text-primary">Pipeline: {phaseLabel}. </span>
      ) : null}
      {COMPARE_RUN_PICKER_FINALIZED_DISCIPLINE_LINE}
    </p>
  );
}