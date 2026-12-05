import type { ApiLoadFailureState } from "@/lib/api-load-failure";
import { compareRunPairBlockedReason } from "@/lib/compare/compare-run-pair-blocked-reason";

/** Wave-53 suggestion 632: surface lifecycle/sealed-hash run export history 409 copy. */
export function runExportHistoryBlockedReason(failure: ApiLoadFailureState | null): string | null {
  return compareRunPairBlockedReason(failure);
}

/** A Career eligibility veto is distinct from an unavailable or unsealed review. */
export function runExportHistoryCareerBlockedReason(failure: ApiLoadFailureState | null): string | null {
  if (failure?.httpStatus !== 409 || !failure.problem?.type?.endsWith("#career-artifact-blocked")) {
    return null;
  }

  return failure.problem.detail?.trim() || null;
}
