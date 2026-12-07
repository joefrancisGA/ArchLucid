import "server-only";

import { getRunDetail } from "@/lib/api/architecture-runs-read-detail-artifacts";
import { resolveScopedContradictionChecklist } from "@/lib/findings/resolve-scoped-contradiction-checklist";
import { normalizeProjectId, projectIdFromScopeHeaders } from "@/lib/operator/operator-resource-scope";
import { resolveServerScopeHeadersForRun } from "@/lib/server-run-scope";
import type { RunDetail } from "@/types/authority";

/** Read the existing operator envelope only on the deferred findings surface for a review with a recorded conflict. */
export async function loadScopedContradictionChecklist(runId: string, summary: RunDetail, anchorGraphSnapshotId?: string) {
  let resolvedHeaders: ReturnType<typeof resolveServerScopeHeadersForRun> | undefined;
  const resolveScopeHeaders = () => resolvedHeaders ??= resolveServerScopeHeadersForRun(runId);

  return resolveScopedContradictionChecklist(runId, summary, anchorGraphSnapshotId, {
    resolveScopeProjectId: async () => {
      const scopeHeaders = await resolveScopeHeaders();

      return normalizeProjectId(projectIdFromScopeHeaders(scopeHeaders));
    },
    resolveScopeHeaders,
    fetchRunDetail: async (id, scopeHeaders) => (await getRunDetail(id, { scopeHeaders })).data,
  });
}
