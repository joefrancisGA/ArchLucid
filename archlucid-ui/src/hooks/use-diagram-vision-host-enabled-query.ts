"use client";

import { probeDiagramVisionHostEnabled } from "@/lib/architecture/probe-diagram-vision-host-enabled";
import { shouldSkipLiveAuthorityRunScopedApi } from "@/lib/operator-static-demo/run-scoped-live-api";
import { createOperatorQueryHook } from "@/lib/query/create-operator-query-hook";
import { operatorQueryKeys } from "@/lib/query/operator-query-keys";

type UseDiagramVisionHostEnabledQueryOptions = {
  readonly enabled?: boolean;
};

/** Whether the deployment exposes opt-in diagram vision ingest for a live authority run id. */
export function useDiagramVisionHostEnabledQuery(
  runId: string | null | undefined,
  options?: UseDiagramVisionHostEnabledQueryOptions,
) {
  const trimmedRunId = runId?.trim() ?? "";
  const queryEnabled = (options?.enabled ?? true) && trimmedRunId.length > 0;
  const skipLiveProbe = trimmedRunId.length > 0 && shouldSkipLiveAuthorityRunScopedApi(trimmedRunId);

  return createOperatorQueryHook<boolean>({
    queryKey: operatorQueryKeys.diagramVisionHostEnabled(trimmedRunId),
    queryFn: async () => await probeDiagramVisionHostEnabled(trimmedRunId),
    enabled: queryEnabled && !skipLiveProbe,
    staleTime: 5 * 60 * 1000,
  });
}