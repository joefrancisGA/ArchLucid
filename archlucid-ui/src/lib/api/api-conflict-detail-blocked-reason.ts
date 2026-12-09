import type { ApiLoadFailureState } from "@/lib/api-load-failure";

/** Returns server-provided 409 copy when present; otherwise null so callers can apply context-specific fallback. */
export function apiConflictDetailOrNull(failure: ApiLoadFailureState | null): string | null {
  if (failure === null || failure.httpStatus !== 409) {
    return null;
  }

  const detail = failure.problem?.detail?.trim() ?? failure.message.trim();

  if (detail.length > 0) {
    return detail;
  }

  return null;
}