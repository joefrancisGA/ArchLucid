import type { ApiLoadFailureState } from "@/lib/api-load-failure";

function architectureDraftListConflictDetailOrNull(failure: ApiLoadFailureState | null): string | null {
  if (failure === null || failure.httpStatus !== 409) {
    return null;
  }

  const detail = failure.problem?.detail?.trim() ?? failure.message.trim();

  if (detail.length > 0) {
    return detail;
  }

  return null;
}

/** Wave-61 suggestion 723: surface lifecycle/sealed-hash draft list 409 copy. */
export function architectureDraftListBlockedReason(failure: ApiLoadFailureState | null): string | null {
  return architectureDraftListConflictDetailOrNull(failure);
}

/** Wave-61 suggestion 724: surface lifecycle/sealed-hash draft questions and branch-quota 409 copy. */
export function architectureDraftQuestionsBlockedReason(failure: ApiLoadFailureState | null): string | null {
  return architectureDraftListConflictDetailOrNull(failure);
}

export function architectureDraftBranchQuotaBlockedReason(failure: ApiLoadFailureState | null): string | null {
  return architectureDraftListConflictDetailOrNull(failure);
}
