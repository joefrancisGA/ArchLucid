"use client";

import { verifyRunExportLineage } from "@/lib/api/export-lineage-verify-api";
import type { ApiLoadFailureState } from "@/lib/api-load-failure";
import { toApiLoadFailure } from "@/lib/api-load-failure";
import { exportLineageVerifyBlockedReason } from "@/lib/exports/export-lineage-verify-blocked-reason";
import { shouldDisableLiveRunScopedOperatorQuery } from "@/lib/operator-static-demo/run-scoped-live-operator-query";
import { createOperatorQueryHook } from "@/lib/query/create-operator-query-hook";
import { operatorQueryKeys } from "@/lib/query/operator-query-keys";

type UseExportLineageVerifyQueryOptions = {
  readonly runId: string;
  readonly enabled?: boolean;
};

export function useExportLineageVerifyQuery(options: UseExportLineageVerifyQueryOptions) {
  const runId = options.runId.trim();
  const skipLiveRunScopedApi = shouldDisableLiveRunScopedOperatorQuery(runId);
  const enabled = (options.enabled ?? true) && runId.length > 0 && !skipLiveRunScopedApi;

  const query = createOperatorQueryHook({
    queryKey: operatorQueryKeys.exportLineageVerify(runId),
    queryFn: () => verifyRunExportLineage(runId),
    enabled,
  });

  if (skipLiveRunScopedApi) {
    return {
      ...query,
      isPending: false,
      isFetching: false,
      isFetched: true,
      isError: false,
      failure: null,
      blockedReason: null,
    };
  }

  const failure: ApiLoadFailureState | null = query.isError ? toApiLoadFailure(query.error) : null;
  const blockedReason = exportLineageVerifyBlockedReason(failure);

  return {
    ...query,
    failure,
    blockedReason,
  };
}
