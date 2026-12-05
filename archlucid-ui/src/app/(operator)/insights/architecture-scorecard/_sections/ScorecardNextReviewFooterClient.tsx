"use client";

import { useEffect, useMemo, useState } from "react";

import { useOperatorScopeRecord } from "@/hooks/use-operator-scope-record";
import { listRunsByProjectPaged } from "@/lib/api";
import { ARCHITECTURE_SCORECARD_PATH } from "@/lib/architecture/architecture-scorecard-route";
import { buyerFacingReviewTitleFromSummary } from "@/lib/buyer/buyer-facing-review-title";
import { coerceRunSummaryPaged } from "@/lib/operator/operator-response-guards";
import { getEffectiveBrowserProxyScopeHeaders } from "@/lib/operator/operator-scope-storage";
import { projectIdFromScopeHeaders } from "@/lib/operator/operator-resource-scope";
import { enrichRunsListWithStaticDemoFallback } from "@/lib/operator/operator-runs-list-with-demo-fallback";
import { resolveNextRunsListRow } from "@/lib/resolve-next-runs-list-row";
import type { RunSummary } from "@/types/authority";

import { ScorecardNextReviewFooter } from "./ScorecardNextReviewFooter";

export type ScorecardNextReviewFooterClientProps = {
  readonly runId: string;
};

/** Loads reviews list context and renders the next-review scorecard footer when available. */
export function ScorecardNextReviewFooterClient(
  props: ScorecardNextReviewFooterClientProps,
): React.JSX.Element | null {
  const scope = useOperatorScopeRecord();
  const loadKey = JSON.stringify([scope?.tenantId, scope?.workspaceId, scope?.projectId, props.runId]);

  // Discard the previous link as soon as its review or operator scope changes.
  return <ScopedScorecardNextReviewFooter key={loadKey} runId={props.runId} />;
}

function ScopedScorecardNextReviewFooter({ runId }: ScorecardNextReviewFooterClientProps): React.JSX.Element | null {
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

  const nextReview = useMemo(() => {
    const target = resolveNextRunsListRow(runs, runId);

    if (target === null) {
      return null;
    }

    const match = runs.find((run) => run.runId === target.runId);
    const reviewTitle =
      match !== undefined ? buyerFacingReviewTitleFromSummary(match) : target.reviewTitle;

    return {
      runId: target.runId,
      reviewTitle,
      href: `${ARCHITECTURE_SCORECARD_PATH}?runId=${encodeURIComponent(target.runId)}`,
    };
  }, [runId, runs]);

  if (nextReview === null) {
    return null;
  }

  return <ScorecardNextReviewFooter target={nextReview} />;
}
