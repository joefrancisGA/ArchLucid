import type { ApiLoadFailureState } from "@/lib/api-load-failure";
import { apiConflictDetailOrNull } from "@/lib/api/api-conflict-detail-blocked-reason";

/** Wave-67 suggestion 799: surface lifecycle/sealed-hash wizard intake draft PUT 409 copy. */
export function wizardIntakeDraftMutationBlockedReason(failure: ApiLoadFailureState | null): string | null {
  return apiConflictDetailOrNull(failure);
}
