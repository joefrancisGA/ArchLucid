"use client";

import { useQuery } from "@tanstack/react-query";

import { useOperatorScopeQueryKey } from "@/hooks/use-operator-scope-query-key";
import { getComplianceDriftTrend } from "@/lib/api";
import { operatorQueryKeys } from "@/lib/query/operator-query-keys";
import {
  OPERATOR_QUERY_GC_MS,
  OPERATOR_QUERY_STALE_MS,
} from "@/lib/query/operator-query-stale-time";
import type { ComplianceDriftTrendPoint } from "@/types/governance-dashboard";

type UseComplianceDriftTrendRangeQueryOptions = {
  readonly enabled?: boolean;
};

export function useComplianceDriftTrendRangeQuery(
  fromUtc: string,
  toUtc: string,
  options?: UseComplianceDriftTrendRangeQueryOptions,
) {
  const scope = useOperatorScopeQueryKey();
  const trimmedFromUtc = fromUtc.trim();
  const trimmedToUtc = toUtc.trim();
  const boundsReady = trimmedFromUtc.length > 0 && trimmedToUtc.length > 0;

  return useQuery<ComplianceDriftTrendPoint[]>({
    queryKey: operatorQueryKeys.complianceDriftTrendRange(scope, trimmedFromUtc, trimmedToUtc),
    queryFn: () => getComplianceDriftTrend(trimmedFromUtc, trimmedToUtc, 1440),
    enabled: (options?.enabled ?? true) && boundsReady,
    staleTime: OPERATOR_QUERY_STALE_MS,
    gcTime: OPERATOR_QUERY_GC_MS,
    retry: false,
  });
}
