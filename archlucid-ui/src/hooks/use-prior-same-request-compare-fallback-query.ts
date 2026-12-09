"use client";

import { pickPriorForSameRequestFromRunSummaries } from "@/components/BeforeAfterDelta/pick-prior-from-run-summaries";
import {
  getRunSummary,
  listRunsByProjectPaged,
  listRunsInScopePaged,
  shouldListReviewsAcrossProjectSlugs,
} from "@/lib/api/architecture-runs";
import { shouldDisableLiveRunScopedOperatorQuery } from "@/lib/operator-static-demo/run-scoped-live-operator-query";
import { runSummaryBlockedReason } from "@/lib/runs/run-summary-blocked-reason";
import type { ApiLoadFailureState } from "@/lib/api-load-failure";
import { toApiLoadFailure } from "@/lib/api-load-failure";
import { createOperatorQueryHook } from "@/lib/query/create-operator-query-hook";
import { operatorQueryKeys } from "@/lib/query/operator-query-keys";

/** Aligns with run-detail workspace lookback when recent-deltas max is 25. */
const RUN_LIST_FALLBACK_TAKE = 60;

export type PriorSameRequestCompareFallbackResult = {
  readonly priorRunId: string | null;
};

async function fetchPriorSameRequestCompareFallback(
  runId: string,
): Promise<PriorSameRequestCompareFallbackResult> {
  const summary = await getRunSummary(runId);
  const projectId = summary.projectId?.trim() ?? "default";
  const listPage = shouldListReviewsAcrossProjectSlugs(projectId)
    ? await listRunsInScopePaged(1, RUN_LIST_FALLBACK_TAKE)
    : await listRunsByProjectPaged(projectId, 1, RUN_LIST_FALLBACK_TAKE);
  const prior = pickPriorForSameRequestFromRunSummaries(summary, listPage.items);

  return {
    priorRunId: prior?.runId ?? null,
  };
}

type UsePriorSameRequestCompareFallbackQueryOptions = {
  readonly enabled?: boolean;
};

export function usePriorSameRequestCompareFallbackQuery(
  runId: string,
  options?: UsePriorSameRequestCompareFallbackQueryOptions,
) {
  const trimmed = runId.trim();
  const skipLiveRunScopedApi = shouldDisableLiveRunScopedOperatorQuery(trimmed);

  const query = createOperatorQueryHook<PriorSameRequestCompareFallbackResult>({
    queryKey: operatorQueryKeys.priorSameRequestCompareFallback(trimmed),
    queryFn: () => fetchPriorSameRequestCompareFallback(trimmed),
    enabled: (options?.enabled ?? true) && trimmed.length > 0 && !skipLiveRunScopedApi,
  });

  if (skipLiveRunScopedApi) {
    return {
      ...query,
      isPending: false,
      isFetching: false,
      isFetched: true,
      isError: false,
      data: { priorRunId: null },
      failure: null,
      blockedReason: null,
    };
  }

  const failure: ApiLoadFailureState | null = query.isError ? toApiLoadFailure(query.error) : null;
  const blockedReason = runSummaryBlockedReason(failure);

  return {
    ...query,
    failure,
    blockedReason,
  };
}
