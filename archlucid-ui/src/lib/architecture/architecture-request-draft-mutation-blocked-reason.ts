import type { ApiLoadFailureState } from "@/lib/api-load-failure";
import { apiConflictDetailOrNull } from "@/lib/api/api-conflict-detail-blocked-reason";

/** Wave-105 suggestion 1256: surface lifecycle/sealed-hash architecture request draft POST 409 copy. */
export function architectureRequestDraftMutationBlockedReason(
  failure: ApiLoadFailureState | null,
): string | null {
  return apiConflictDetailOrNull(failure);
}
