"use client";

import { useEffect, useMemo, useState } from "react";

import { useProductLine } from "@/components/product-line/ProductLineProvider";
import { listRunsByProjectPaged } from "@/lib/api";
import { buyerFacingReviewTitleFromSummary } from "@/lib/buyer/buyer-facing-review-title";
import { coerceRunSummaryPaged } from "@/lib/operator/operator-response-guards";
import { getEffectiveBrowserProxyScopeHeaders } from "@/lib/operator/operator-scope-storage";
import { projectIdFromScopeHeaders } from "@/lib/operator/operator-resource-scope";
import { enrichRunsListWithStaticDemoFallback } from "@/lib/operator/operator-runs-list-with-demo-fallback";
import { standardsAndRulesPathForProductLine } from "@/lib/product-line/securenow-compliance-routes";
import { resolveNextRunsListRow } from "@/lib/resolve-next-runs-list-row";
import type { RunSummary } from "@/types/authority";

import {
  GovernanceStandardsRulesNextReviewFooter,
  standardsRulesNextReviewHref,
} from "./GovernanceStandardsRulesNextReviewFooter";

export type GovernanceStandardsRulesNextReviewFooterClientProps = {
  readonly runId: string;
};

/** Loads reviews list context and renders the next-review standards footer when available. */
export function GovernanceStandardsRulesNextReviewFooterClient(
  props: GovernanceStandardsRulesNextReviewFooterClientProps,
): React.JSX.Element | null {
  const { productLine } = useProductLine();
  const [runs, setRuns] = useState<readonly RunSummary[]>([]);

  useEffect(() => {
    let cancelled = false;

    async function loadRuns(): Promise<void> {
      const scopeHeaders = getEffectiveBrowserProxyScopeHeaders();
      const projectId = projectIdFromScopeHeaders(scopeHeaders) ?? "default";

      try {
        const raw: unknown = await listRunsByProjectPaged(projectId, 1, 100, { scopeHeaders });
        const coerced = coerceRunSummaryPaged(raw, { page: 1 });

        if (cancelled) {
          return;
        }

        if (!coerced.ok) {
          setRuns([]);

          return;
        }

        setRuns(enrichRunsListWithStaticDemoFallback(coerced.value.items, projectId));
      } catch {

        if (!cancelled) {
          setRuns([]);
        }
      }
    }

    void loadRuns();

    return () => {
      cancelled = true;
    };
  }, []);

  const nextReview = useMemo(() => {
    const target = resolveNextRunsListRow(runs, props.runId);

    if (target === null) {
      return null;
    }

    const match = runs.find((run) => run.runId === target.runId);
    const reviewTitle =
      match !== undefined ? buyerFacingReviewTitleFromSummary(match) : target.reviewTitle;

    return {
      runId: target.runId,
      reviewTitle,
      href: standardsRulesNextReviewHref(target.runId, standardsAndRulesPathForProductLine(productLine)),
    };
  }, [productLine, props.runId, runs]);

  if (nextReview === null) {
    return null;
  }

  return <GovernanceStandardsRulesNextReviewFooter target={nextReview} />;
}