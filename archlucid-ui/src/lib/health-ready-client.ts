import { selectSuccessfulHealthReadySummary, type HealthReadyResponse } from "@/lib/health-dashboard-ready";
import { fetchHealthReadyReport } from "@/lib/fetch-health-ready";
import { operatorQueryKeys } from "@/lib/query/operator-query-keys";
import { getOperatorQueryClient } from "@/lib/query/operator-query-client";
import { OPERATOR_QUERY_STALE_MS } from "@/lib/query/operator-query-stale-time";

/** Imperative read through the shared TanStack Query cache. */
export async function fetchHealthReadySummaryCached(
  options?: { force?: boolean },
): Promise<HealthReadyResponse | null> {
  const queryClient = getOperatorQueryClient();

  if (options?.force === true) {
    await queryClient.invalidateQueries({ queryKey: operatorQueryKeys.healthReadySummary });
  }

  const read = await queryClient.fetchQuery({
    queryKey: operatorQueryKeys.healthReadySummary,
    queryFn: fetchHealthReadyReport,
    staleTime: OPERATOR_QUERY_STALE_MS,
  });

  return selectSuccessfulHealthReadySummary(read);
}

/** Clears cached health readiness (for example in Vitest). */
export async function invalidateHealthReadySummaryCache(): Promise<void> {
  const queryClient = getOperatorQueryClient();

  await queryClient.invalidateQueries({ queryKey: operatorQueryKeys.healthReadySummary });
}
