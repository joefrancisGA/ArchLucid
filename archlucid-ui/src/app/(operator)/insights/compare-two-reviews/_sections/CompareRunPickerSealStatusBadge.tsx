"use client";

import type { ReactElement } from "react";

import { cn } from "@/lib/utils";
import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { COMPARE_RUN_PICKER_SEAL_STATUS_SEALED_BADGE_LINE } from "@/lib/architecture/compare-run-picker-seal-status-sealed-badge-copy";
import { COMPARE_RUN_PICKER_SEAL_STATUS_UNSEALED_BADGE_LINE } from "@/lib/architecture/compare-run-picker-seal-status-unsealed-badge-copy";
import {
  compareRunPickerIsSealedForCompare,
  compareRunPickerSelectionMatchesRun,
} from "@/lib/compare/compare-run-picker-seal-status";
import type { RunSummary } from "@/types/authority";

export type CompareRunPickerSealStatusBadgeProps = {
  readonly runId: string;
  readonly pickedSummary: RunSummary | null;
  readonly summaryBlockedReason?: string | null;
  readonly testId: string;
};

export function CompareRunPickerSealStatusBadge(props: CompareRunPickerSealStatusBadgeProps): ReactElement | null {
  if (!compareRunPickerSelectionMatchesRun(props.runId, props.pickedSummary)) {
    return null;
  }

  const sealed = compareRunPickerIsSealedForCompare(props.pickedSummary, props.summaryBlockedReason ?? null);

  return (
    <p className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)} data-testid={props.testId}>
      <span className="font-medium text-al-text-primary">{sealed ? "Sealed:" : "Not sealed:"}</span>{" "}
      {sealed ? COMPARE_RUN_PICKER_SEAL_STATUS_SEALED_BADGE_LINE : COMPARE_RUN_PICKER_SEAL_STATUS_UNSEALED_BADGE_LINE}
    </p>
  );
}
