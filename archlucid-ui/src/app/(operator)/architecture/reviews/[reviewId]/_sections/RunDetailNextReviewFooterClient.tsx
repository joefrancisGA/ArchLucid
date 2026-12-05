"use client";

import { useEffect, useMemo, useState } from "react";

import { useOperatorScopeRecord } from "@/hooks/use-operator-scope-record";
import { listRunsByProjectPaged } from "@/lib/api";
import { buyerFacingReviewTitleFromSummary } from "@/lib/buyer/buyer-facing-review-title";
import { coerceRunSummaryPaged } from "@/lib/operator/operator-response-guards";
import { getEffectiveBrowserProxyScopeHeaders } from "@/lib/operator/operator-scope-storage";
import { projectIdFromScopeHeaders } from "@/lib/operator/operator-resource-scope";
import { tryShowcaseSpineRunSummariesPaged } from "@/lib/operator/operator-static-demo";
import { enrichRunsListWithStaticDemoFallback } from "@/lib/operator/operator-runs-list-with-demo-fallback";
import { shouldSkipLiveAuthorityRunScopedApi } from "@/lib/operator-static-demo/run-scoped-live-api";
import { resolveNextRunsListRow } from "@/lib/resolve-next-runs-list-row";
import type { RunSummary } from "@/types/authority";

import { RunDetailNextReviewFooter } from "./RunDetailNextReviewFooter";

export type RunDetailNextReviewFooterClientProps = {
  readonly runId: string;
};

/** Loads reviews list context and renders the next-review footer when available. */
export function RunDetailNextReviewFooterClient(
  props: RunDetailNextReviewFooterClientProps,
): React.JSX.Element | null {
  // Still subscribe to operator-scope changes so this component re-renders when scope updates,
  // but derive the remount key from the same effective scope headers used by the fetch below.
  const scope = useOperatorScopeRecord();

  const loadKey = useMemo(() => {
    const scopeHeaders = getEffectiveBrowserProxyScopeHeaders();
    const projectId = projectIdFromScopeHeaders(scopeHeaders);

    // Ensure stable key generation regardless of object key insertion order.
    const stableHeaders = JSON.stringify(
      Object.entries(scopeHeaders)
        .sort(([a], [b]) => a.localeCompare(b))
        .map(([key, value]) => [key, value] as const),
    );

    return JSON.stringify([projectId ?? null, stableHeaders, props.runId]);
  }, [scope, props.runId]);

  // Drop previous results immediately on navigation or a workspace/project switch.
  return <ScopedNextReviewFooter key={loadKey} runId={props.runId} />;
}

function ScopedNextReviewFooter({ runId }: RunDetailNextReviewFooterClientProps): React.JSX.Element | null {
  const [runs, setRuns] = useState<readonly RunSummary[]>([]);

  useEffect(() => {
    const scopeHeaders = getEffectiveBrowserProxyScopeHeaders();
    const projectId = projectIdFromScopeHeaders(scopeHeaders);

    if (projectId === undefined) {
      return;
    }

    if (shouldSkipLiveAuthorityRunScopedApi(runId)) {
      const showcaseSpinePaged = tryShowcaseSpineRunSummariesPaged(projectId, runId);

      if (showcaseSpinePaged !== null) {
        setRuns(showcaseSpinePaged.items);
        return;
      }
    }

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
  }, [runId]);

  const nextReview = useMemo(() => {
    const target = resolveNextRunsListRow(runs, runId);

    if (target === null) {
      return null;
    }

    const match = runs.find((run) => run.runId === target.runId);

    if (match !== undefined) {
      return {
        ...target,
        reviewTitle: buyerFacingReviewTitleFromSummary(match),
      };
    }

    return target;
  }, [runId, runs]);

  if (nextReview === null) {
    return null;
  }

  return <RunDetailNextReviewFooter target={nextReview} />;
}
