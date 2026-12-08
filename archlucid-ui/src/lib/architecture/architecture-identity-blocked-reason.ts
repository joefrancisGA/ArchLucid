import type { ApiLoadFailureState } from "@/lib/api-load-failure";
import { apiConflictDetailOrNull } from "@/lib/api/api-conflict-detail-blocked-reason";

/** Wave-59 suggestion 701: surface lifecycle/sealed-hash architecture identity read 409 copy. */
export function architectureIdentityBlockedReason(failure: ApiLoadFailureState | null): string | null {
  return apiConflictDetailOrNull(failure);
}

export function architectureIdentityListBlockedReason(failure: ApiLoadFailureState | null): string | null {
  return apiConflictDetailOrNull(failure);
}
