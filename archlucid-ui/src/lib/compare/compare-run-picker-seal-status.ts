import type { RunSummary } from "@/types/authority";
import { canonicalizeDemoRunId } from "@/lib/demo-run-canonical";

export function compareRunPickerSelectionMatchesRun(runId: string, pickedSummary: RunSummary | null): boolean {
  const trimmed = runId.trim();
  if (trimmed.length === 0 || pickedSummary === null) {
    return false;
  }
  const pickedId = pickedSummary.runId.trim();
  return canonicalizeDemoRunId(pickedId).toLowerCase() === canonicalizeDemoRunId(trimmed).toLowerCase();
}

export function compareRunPickerIsSealedForCompare(
  pickedSummary: RunSummary | null,
  summaryBlockedReason: string | null,
): boolean {
  if (pickedSummary === null) {
    return false;
  }
  if (summaryBlockedReason !== null) {
    return false;
  }
  return pickedSummary.authorityLifecyclePhase === "Complete";
}
