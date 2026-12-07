import type { components } from "@/lib/openapi-schemas";

import { formatExportSealedManifestAwareApiError } from "@/lib/api/export-sealed-manifest-conflict";
import { runExportHistoryBlockedReason } from "@/lib/exports/run-export-history-blocked-reason";
import { runZipCareerBlockedReason } from "@/lib/exports/run-zip-career-readiness";
import { toApiLoadFailure } from "@/lib/api-load-failure";

import { apiGet } from "./http";
import { trimRequiredPathSegment } from "./api-boundary-normalization";

export type RunExportHistoryResponse = components["schemas"]["RunExportHistoryResponse"];

/** Loads persisted export audit rows for a run (whitelabel pre-fill, replay lineage). */
export async function getRunExportHistory(runId: string): Promise<RunExportHistoryResponse> {
  const normalizedRunId = trimRequiredPathSegment(runId, "runId");

  try {
    return await apiGet<RunExportHistoryResponse>(
      `/v1/architecture/review/${encodeURIComponent(normalizedRunId)}/exports`,
    );
  } catch (error: unknown) {
    const failure = toApiLoadFailure(error);
    if (runZipCareerBlockedReason(failure) !== null) {
      // Preserve the structured gate decision so the ZIP control can distinguish it
      // from history-only conflicts, network failures, and missing resources.
      throw error;
    }
    const blockedReason = runExportHistoryBlockedReason(failure);

    throw new Error(blockedReason ?? formatExportSealedManifestAwareApiError(failure));
  }
}
