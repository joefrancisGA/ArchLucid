"use client";

import { useQuery } from "@tanstack/react-query";
import { useSyncExternalStore } from "react";

import { listRunsByProjectPaged } from "@/lib/api";
import { projectIdFromScopeHeaders } from "@/lib/operator/operator-resource-scope";
import { coerceRunSummaryPaged } from "@/lib/operator/operator-response-guards";
import { enrichRunsListWithStaticDemoFallback } from "@/lib/operator/operator-runs-list-with-demo-fallback";
import { subscribeOperatorScopeQueryKey } from "@/lib/operator/operator-scope-query-key";
import { getEffectiveBrowserProxyScopeHeaders } from "@/lib/operator/operator-scope-storage";
import { getOperatorQueryClient } from "@/lib/query/operator-query-client";
import { operatorQueryKeys } from "@/lib/query/operator-query-keys";
import type { RunSummary } from "@/types/authority";

const EMPTY_RUNS: readonly RunSummary[] = [];

function getScopeSnapshot(): string {
  const entries = Object.entries(getEffectiveBrowserProxyScopeHeaders());
  return JSON.stringify(entries.sort(([left], [right]) => left.localeCompare(right)));
}

function getServerScopeSnapshot(): null {
  return null;
}

/** Loads the review list for one footer without keeping results from an old scope or anchor. */
export function useScopedNextReviewRuns(runId: string): readonly RunSummary[] {
  const scope = useSyncExternalStore<string | null>(
    subscribeOperatorScopeQueryKey,
    getScopeSnapshot,
    getServerScopeSnapshot,
  );
  const anchor = runId.trim();
  const query = useQuery({
    queryKey: operatorQueryKeys.nextReviewRuns(scope, anchor),
    enabled: scope !== null && anchor.length > 0,
    gcTime: 0,
    staleTime: 0,
    retry: false,
    refetchOnReconnect: false,
    placeholderData: undefined,
    queryFn: async ({ queryKey: [, , , requestScope], signal }): Promise<readonly RunSummary[]> => {
      if (requestScope === null) {
        return EMPTY_RUNS;
      }

      // Use the exact same effective headers for the request and the cache key.
      const scopeHeaders = Object.fromEntries(JSON.parse(requestScope) as [string, string][]);
      const projectId = projectIdFromScopeHeaders(scopeHeaders) ?? "default";
      const raw = await listRunsByProjectPaged(projectId, 1, 100, { scopeHeaders });
      signal.throwIfAborted();

      const coerced = coerceRunSummaryPaged(raw, { page: 1 });
      return coerced.ok ? enrichRunsListWithStaticDemoFallback(coerced.value.items, projectId) : EMPTY_RUNS;
    },
  }, getOperatorQueryClient());

  return query.isError ? EMPTY_RUNS : (query.data ?? EMPTY_RUNS);
}
