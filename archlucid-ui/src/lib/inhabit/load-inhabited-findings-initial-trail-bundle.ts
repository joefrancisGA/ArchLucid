import "server-only";

import { fetchRunDetailCriticalPageBundle } from "@/lib/fetch-run-detail-page-bundle-client";
import {
  resolveInhabitedFindingsTrailBundleSnapshot,
  type InhabitedFindingsTrailBundleSnapshot,
} from "@/lib/inhabit/inhabited-findings-trail-bundle";
import { isNestedReviewArchitectureMismatch } from "@/lib/architecture/working-architecture-review-routes";
import { resolveServerScopeHeadersForRun } from "@/lib/server-run-scope";

type LoadInhabitedFindingsInitialTrailBundleOptions = {
  readonly expectedArchitectureId?: string | null;
};

/** IP-011 — server prefetch of the existing critical-page bundle for inhabited first paint. */
export async function loadInhabitedFindingsInitialTrailBundle(
  runId: string,
  options?: LoadInhabitedFindingsInitialTrailBundleOptions,
): Promise<InhabitedFindingsTrailBundleSnapshot | null> {
  const trimmedRunId = runId.trim();

  if (trimmedRunId.length === 0) {
    return null;
  }

  try {
    const serverScopeHeaders = await resolveServerScopeHeadersForRun(trimmedRunId);
    const bundleResponse = await fetchRunDetailCriticalPageBundle(trimmedRunId, {
      scopeHeaders: serverScopeHeaders,
    });

    const expectedArchitectureId = options?.expectedArchitectureId?.trim() ?? "";

    if (expectedArchitectureId.length > 0) {
      const runArchitectureId = bundleResponse.data.buyerSummary.run.architectureId ?? null;

      if (isNestedReviewArchitectureMismatch(expectedArchitectureId, runArchitectureId)) {
        return null;
      }
    }

    return resolveInhabitedFindingsTrailBundleSnapshot(trimmedRunId, bundleResponse.data);
  } catch {
    return null;
  }
}
