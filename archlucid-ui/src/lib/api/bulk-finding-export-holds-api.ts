import { apiGet } from "./http";
import { encodeRequiredPathSegment } from "./api-boundary-normalization";
import { overlayBulkFindingExportHolds } from "@/lib/findings/bulk-finding-export-holds";
import type { QuickDecisionFinding } from "@/lib/quick-decision-finding-from-detail";

export async function loadBulkFindingExportHolds(
  runId: string,
  findings: readonly QuickDecisionFinding[],
  signal: AbortSignal,
): Promise<readonly QuickDecisionFinding[]> {
  const path = `/v1/architecture/review/${encodeRequiredPathSegment(runId, "runId")}/findings`;
  return overlayBulkFindingExportHolds(runId, findings,
    (query, requestSignal) => apiGet(`${path}?${query}`, { signal: requestSignal }), signal);
}
