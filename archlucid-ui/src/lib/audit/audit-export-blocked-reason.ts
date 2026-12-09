import type { ApiLoadFailureState } from "@/lib/api-load-failure";
import { apiConflictDetailOrNull } from "@/lib/api/api-conflict-detail-blocked-reason";

/** Wave-43 suggestion 502–504: surface lifecycle/sealed-hash audit CSV export 409 copy. */
export function auditExportBlockedReason(failure: ApiLoadFailureState | null): string | null {
  return apiConflictDetailOrNull(failure);
}
