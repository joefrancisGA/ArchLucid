"use client";

import { useEffect, useState, type ReactElement } from "react";

import { useOperatorScopeRecord } from "@/hooks/use-operator-scope-record";
import { listRunsByProjectPaged } from "@/lib/api";
import { projectIdFromScopeHeaders } from "@/lib/operator/operator-resource-scope";
import { coerceRunSummaryPaged } from "@/lib/operator/operator-response-guards";
import { enrichRunsListWithStaticDemoFallback } from "@/lib/operator/operator-runs-list-with-demo-fallback";
import { getEffectiveBrowserProxyScopeHeaders } from "@/lib/operator/operator-scope-storage";
import type { RunSummary } from "@/types/authority";

type ScopedInsightReviewListProps = {
  readonly anchorRunId: string;
  readonly children: (runs: readonly RunSummary[]) => ReactElement | null;
};

/** Shares the list lifetime for next-review links without imposing a route or target policy. */
export function ScopedInsightReviewList({ anchorRunId, children }: ScopedInsightReviewListProps): ReactElement | null {
  const scope = useOperatorScopeRecord();

  if (anchorRunId.length === 0) {
    return null;
  }

  // The old link must disappear before a new request can resolve.
  const key = JSON.stringify([scope?.tenantId, scope?.workspaceId, scope?.projectId, anchorRunId]);
  return <ActiveInsightReviewList key={key}>{children}</ActiveInsightReviewList>;
}

function ActiveInsightReviewList({ children }: Pick<ScopedInsightReviewListProps, "children">): ReactElement | null {
  const [runs, setRuns] = useState<readonly RunSummary[]>([]);

  useEffect(() => {
    const scopeHeaders = getEffectiveBrowserProxyScopeHeaders();
    const projectId = projectIdFromScopeHeaders(scopeHeaders) ?? "default";
    let active = true;

    void (async () => {
      try {
        const raw: unknown = await listRunsByProjectPaged(projectId, 1, 100, { scopeHeaders });

        if (!active) {
          return;
        }

        const coerced = coerceRunSummaryPaged(raw, { page: 1 });
        setRuns(coerced.ok ? enrichRunsListWithStaticDemoFallback(coerced.value.items, projectId) : []);
      } catch {
        if (active) {
          setRuns([]);
        }
      }
    })();

    return () => {
      active = false;
    };
  }, []);

  return children(runs);
}
