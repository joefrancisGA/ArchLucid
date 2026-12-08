import type { ApiLoadFailureState } from "@/lib/api-load-failure";
import { apiConflictDetailOrNull } from "@/lib/api/api-conflict-detail-blocked-reason";

/** Wave-47 suggestion 552: surface sealed-hash seal-delta read 409 copy. */
export function architectureSealDeltaBlockedReason(failure: ApiLoadFailureState | null): string | null {
  return apiConflictDetailOrNull(failure);
}
