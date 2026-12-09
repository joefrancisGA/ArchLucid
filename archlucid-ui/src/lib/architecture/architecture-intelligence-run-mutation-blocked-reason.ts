import type { ApiLoadFailureState } from "@/lib/api-load-failure";
import { apiConflictDetailOrNull } from "@/lib/api/api-conflict-detail-blocked-reason";

/** Wave-72 suggestion 855: surface lifecycle/sealed-hash architecture-intelligence mutation POST 409 copy. */
export function architectureIntelligenceRunMutationBlockedReason(
  failure: ApiLoadFailureState | null,
): string | null {
  return apiConflictDetailOrNull(failure);
}
