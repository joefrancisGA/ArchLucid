"use client";

import { useQuery } from "@tanstack/react-query";

import {
  selectDiagnosticHealthReadySummary,
  selectSuccessfulHealthReadySummary,
  type HealthReadyRead,
  type HealthReadyResponse,
} from "@/lib/health-dashboard-ready";
import { fetchHealthReadyReport } from "@/lib/fetch-health-ready";
import { operatorQueryKeys } from "@/lib/query/operator-query-keys";
import {
  OPERATOR_QUERY_GC_MS,
  OPERATOR_QUERY_STALE_MS,
} from "@/lib/query/operator-query-stale-time";
import { resolveShellBannerPollIntervalMs } from "@/lib/shell-banner-poll-policy";

type UseHealthReadySummaryQueryOptions = {
  readonly enabled?: boolean;
  /** Include a validated HTTP 503 report for status displays, not availability or gate decisions. */
  readonly includeUnreadyReport?: boolean;
  /** When true, failed readiness reads throw so refetch errors preserve the last good payload. */
  readonly throwOnUnavailable?: boolean;
  readonly documentHidden?: boolean;
  readonly shouldPoll?: (status: HealthReadyResponse | undefined) => boolean;
  readonly intervalMs?: number;
};

export function useHealthReadySummaryQuery(options?: UseHealthReadySummaryQueryOptions) {
  const throwOnUnavailable = options?.throwOnUnavailable === true;
  const select = options?.includeUnreadyReport
    ? selectDiagnosticHealthReadySummary
    : selectSuccessfulHealthReadySummary;

  return useQuery<HealthReadyRead | null, Error, HealthReadyResponse | null>({
    // Cache the classified response once. Each observer selects only the view it needs.
    queryKey: operatorQueryKeys.healthReadySummary,
    queryFn: async () => {
      const result = await fetchHealthReadyReport();

      if (throwOnUnavailable && select(result) === null) {
        throw new Error("health-ready-summary-unavailable");
      }

      return result;
    },
    select,
    enabled: options?.enabled ?? true,
    refetchInterval: (query) =>
      resolveShellBannerPollIntervalMs({
        enabled: options?.enabled ?? true,
        documentHidden: options?.documentHidden ?? false,
        shouldPoll: options?.shouldPoll?.(select(query.state.data ?? null) ?? undefined) ?? false,
        intervalMs: options?.intervalMs,
      }),
    refetchIntervalInBackground: false,
    retry: false,
    staleTime: OPERATOR_QUERY_STALE_MS,
    gcTime: OPERATOR_QUERY_GC_MS,
  });
}
