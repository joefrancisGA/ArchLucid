import "server-only";

import { readAnalysisCoverage } from "@/lib/analysis-coverage";
import { getRunDetail } from "@/lib/api/architecture-runs-read-detail-artifacts";
import { resolveFindingsSnapshotInsightDensityView } from "@/lib/findings/findings-snapshot-insight-density";
import { normalizeProjectId, projectIdFromScopeHeaders } from "@/lib/operator/operator-resource-scope";
import { isLiveAuthorityRunId, shouldSkipLiveAuthorityRunScopedApi } from "@/lib/operator-static-demo/run-scoped-live-api";
import { resolveServerScopeHeadersForRun } from "@/lib/server-run-scope";
import type { RunDetail } from "@/types/authority";

function runKey(value: string): string {
  return value.trim().replaceAll("-", "").toLowerCase();
}

/** Read the existing operator envelope only on the deferred findings surface for a review with a recorded conflict. */
export async function loadScopedContradictionChecklist(runId: string, summary: RunDetail, anchorGraphSnapshotId?: string) {
  const graphMatches = (detail: RunDetail) => anchorGraphSnapshotId === undefined
    || (runKey(anchorGraphSnapshotId).length > 0
      && typeof detail.run.graphSnapshotId === "string"
      && runKey(detail.run.graphSnapshotId) === runKey(anchorGraphSnapshotId));
  const projected = resolveFindingsSnapshotInsightDensityView(summary);
  if (anchorGraphSnapshotId !== undefined && (runKey(summary.run.runId) !== runKey(runId) || !graphMatches(summary))) {
    return { ...projected, checklistCoverage: [] };
  }
  const coverage = readAnalysisCoverage(summary) ?? readAnalysisCoverage(summary.findingCoverageSummary);
  if (projected.checklistCoverage.some((row) => row.contradiction !== undefined)
    || !Array.isArray(coverage?.reasonCodes) || !coverage.reasonCodes.includes("unresolved_evidence_conflict")
    || !isLiveAuthorityRunId(runId) || shouldSkipLiveAuthorityRunScopedApi(runId)
    || runKey(summary.run.runId) !== runKey(runId)) return projected;

  const summaryProject = normalizeProjectId(summary.run.scopeProjectId);
  if (!summaryProject) return projected;

  try {
    const scopeHeaders = await resolveServerScopeHeadersForRun(runId);
    if (normalizeProjectId(projectIdFromScopeHeaders(scopeHeaders)) !== summaryProject) return projected;
    const { data } = await getRunDetail(runId, { scopeHeaders });
    if (runKey(data.run.runId) !== runKey(runId) || normalizeProjectId(data.run.scopeProjectId) !== summaryProject
      || !graphMatches(data)) return projected;

    const scoped = resolveFindingsSnapshotInsightDensityView(data).checklistCoverage
      .filter((row) => row.contradiction !== undefined);

    // Keep checklistCoverage ordering stable by substituting scoped rows in-place.
    const scopedByFindingId = new Map(scoped.map((row) => [row.findingId, row]));
    const usedFindingIds = new Set<string>();

    const checklistCoverage = projected.checklistCoverage.map((row) => {
      const replacement = scopedByFindingId.get(row.findingId);
      if (!replacement) return row;
      usedFindingIds.add(row.findingId);
      return replacement;
    });

    // Append any scoped findings that weren't present in the original list.
    for (const row of scoped) {
      if (!usedFindingIds.has(row.findingId)) checklistCoverage.push(row);
    }

    return { ...projected, checklistCoverage };
  } catch {
    // An absent, inaccessible or stale representation never clears the existing conflict signal.
    return projected;
  }
}
