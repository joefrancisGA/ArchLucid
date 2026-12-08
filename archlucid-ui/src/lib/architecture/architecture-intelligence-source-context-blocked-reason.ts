import type { ApiLoadFailureState } from "@/lib/api-load-failure";
import { apiConflictDetailOrNull } from "@/lib/api/api-conflict-detail-blocked-reason";

/** Wave-51 suggestion 605: surface lifecycle/sealed-hash Architecture Intelligence source-context 409 copy. */
export function architectureIntelligenceSourceContextBlockedReason(
  failure: ApiLoadFailureState | null,
): string | null {
  return apiConflictDetailOrNull(failure);
}
