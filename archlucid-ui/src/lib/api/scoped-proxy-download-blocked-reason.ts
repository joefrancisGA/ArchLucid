import type { ApiLoadFailureState } from "@/lib/api-load-failure";

/** Wave-82 suggestion 979: surface lifecycle/sealed-hash scoped proxy download 409 copy. */
export function scopedProxyDownloadBlockedReason(failure: ApiLoadFailureState | null): string | null {
  if (failure === null || failure.httpStatus !== 409) {
    return null;
  }

  const detail = failure.problem?.detail?.trim() ?? failure.message.trim();

  if (detail.length > 0) {
    return detail;
  }

  // Let downloadScopedProxyFileGet fall back to exportSealedManifestAware copy.
  return null;
}
