import type { ApiLoadFailureState } from "@/lib/api-load-failure";
import { apiConflictDetailOrNull } from "@/lib/api/api-conflict-detail-blocked-reason";
import { formatExportSealedManifestAwareApiError } from "@/lib/api/export-sealed-manifest-conflict";

/** Wave-43 suggestion 505–506: surface lifecycle/sealed-hash Ask stream 409 copy. */
export function askBlockedReason(failure: ApiLoadFailureState | null): string | null {
  return apiConflictDetailOrNull(failure);
}

export function formatAskStreamHttpError(failure: ApiLoadFailureState): string {
  return askBlockedReason(failure) ?? formatExportSealedManifestAwareApiError(failure);
}
