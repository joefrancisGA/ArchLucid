import { readAnalysisCoverage, UNRESOLVED_EVIDENCE_CONFLICT } from "@/lib/analysis-coverage";
import {
  resolveFindingsSnapshotInsightDensityView,
  type FindingsSnapshotInsightDensityView,
} from "@/lib/findings/findings-snapshot-insight-density";
import { normalizeProjectId } from "@/lib/operator/operator-resource-scope";
import { isLiveAuthorityRunId, shouldSkipLiveAuthorityRunScopedApi } from "@/lib/operator-static-demo/run-scoped-live-api";
import type { RunDetail } from "@/types/authority";

function runKey(value: string): string {
  return value.trim().replaceAll("-", "").toLowerCase();
}

export type ScopedContradictionChecklistDeps = {
  readonly resolveScopeProjectId: () => Promise<string | null>;
  readonly resolveScopeHeaders: () => Promise<Record<string, string>>;
  readonly fetchRunDetail: (runId: string, scopeHeaders: Record<string, string>) => Promise<RunDetail>;
};

/** Hydrate scoped contradiction rows from the authenticated run-detail envelope when coverage signals a conflict. */
export async function resolveScopedContradictionChecklist(
  runId: string,
  summary: RunDetail,
  anchorGraphSnapshotId: string | undefined,
  deps: ScopedContradictionChecklistDeps,
): Promise<FindingsSnapshotInsightDensityView> {
  const graphMatches = (detail: RunDetail) =>
    anchorGraphSnapshotId === undefined
    || (runKey(anchorGraphSnapshotId).length > 0
      && typeof detail.run.graphSnapshotId === "string"
      && runKey(detail.run.graphSnapshotId) === runKey(anchorGraphSnapshotId));
  const projected = resolveFindingsSnapshotInsightDensityView(summary);

  if (anchorGraphSnapshotId !== undefined && (runKey(summary.run.runId) !== runKey(runId) || !graphMatches(summary))) {
    return { ...projected, checklistCoverage: [] };
  }

  const coverage = readAnalysisCoverage(summary) ?? readAnalysisCoverage(summary.findingCoverageSummary);

  if (projected.checklistCoverage.some((row) => row.contradiction !== undefined)
    || !Array.isArray(coverage?.reasonCodes) || !coverage.reasonCodes.includes(UNRESOLVED_EVIDENCE_CONFLICT)
    || !isLiveAuthorityRunId(runId) || shouldSkipLiveAuthorityRunScopedApi(runId)
    || runKey(summary.run.runId) !== runKey(runId)) {
    return projected;
  }

  const summaryProject = normalizeProjectId(summary.run.scopeProjectId);

  if (!summaryProject) {
    return projected;
  }

  try {
    const scopeProjectId = normalizeProjectId(await deps.resolveScopeProjectId());

    if (scopeProjectId !== summaryProject) {
      return projected;
    }

    const scopeHeaders = await deps.resolveScopeHeaders();
    const data = await deps.fetchRunDetail(runId, scopeHeaders);

    if (runKey(data.run.runId) !== runKey(runId) || normalizeProjectId(data.run.scopeProjectId) !== summaryProject
      || !graphMatches(data)) {
      return projected;
    }

    const scoped = resolveFindingsSnapshotInsightDensityView(data).checklistCoverage
      .filter((row) => row.contradiction !== undefined);
    const scopedByFindingId = new Map(scoped.map((row) => [row.findingId, row]));
    const usedFindingIds = new Set<string>();

    const checklistCoverage = projected.checklistCoverage.map((row) => {
      const replacement = scopedByFindingId.get(row.findingId);

      if (!replacement) {
        return row;
      }

      usedFindingIds.add(row.findingId);

      return replacement;
    });

    for (const row of scoped) {
      if (!usedFindingIds.has(row.findingId)) {
        checklistCoverage.push(row);
      }
    }

    return { ...projected, checklistCoverage };
  } catch {
    return projected;
  }
}