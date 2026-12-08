import type { ApiLoadFailureState } from "@/lib/api-load-failure";
import { apiConflictDetailOrNull } from "@/lib/api/api-conflict-detail-blocked-reason";

/** Wave-52 suggestion 617: surface lifecycle/sealed-hash architecture-intelligence run model 409 copy. */
export function architectureIntelligenceRunModelBlockedReason(
  failure: ApiLoadFailureState | null,
): string | null {
  return apiConflictDetailOrNull(failure);
}
