import type { ApiLoadFailureState } from "@/lib/api-load-failure";

const CONSULTING_DOCX_CONFLICT_RECOVERY =
  "The review was not exported. Refresh the review and check that it is ready to export before retrying.";

/** Preserve the server's reason for a refused export without inferring a cause when none was supplied. */
export function consultingDocxMutationBlockedReason(failure: ApiLoadFailureState | null): string | null {
  if (failure?.httpStatus !== 409) {
    return null;
  }

  // The HTTP adapter can synthesize a status message or use a generic problem title.
  return failure.problem?.detail?.trim() || CONSULTING_DOCX_CONFLICT_RECOVERY;
}
