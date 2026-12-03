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
export async function loadScopedContradictionChecklist(runId: string, summary: RunDetail) {
  const projected = resolveFindingsSnapshotInsightDensityView(summary);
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
    if (runKey(data.run.runId) !== runKey(runId) || normalizeProjectId(data.run.scopeProjectId) !== summaryProject) return projected;

    const scoped = resolveFindingsSnapshotInsightDensityView(data).checklistCoverage
      .filter((row) => row.contradiction !== undefined);
    const retained = new Set(scoped.map((row) => row.findingId));
    return { ...projected, checklistCoverage: [...projected.checklistCoverage.filter((row) => !retained.has(row.findingId)), ...scoped] };
  } catch {
    // An absent, inaccessible or stale representation never clears the existing conflict signal.
    return projected;
  }
}
