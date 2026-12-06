"use client";

import { cn } from "@/lib/utils";

import { OperatorLoadingNotice } from "@/components/operator/OperatorShellMessage";
import { EvidenceTrailBuyerTraceTable } from "@/app/(operator)/insights/evidence-graph/_sections/EvidenceTrailBuyerTraceTable";
import { useOperatorScopeQueryKey } from "@/hooks/use-operator-scope-query-key";
import { getRunExplanationSummary } from "@/lib/api/architecture-runs";
import { toApiLoadFailure } from "@/lib/api-load-failure";
import { explainRunBlockedReason } from "@/lib/explain/explain-run-blocked-reason";
import { tryStaticDemoExplanationSummary } from "@/lib/operator/operator-static-demo";
import { createOperatorQueryHook } from "@/lib/query/create-operator-query-hook";
import { operatorQueryKeys } from "@/lib/query/operator-query-keys";
import { resolveFindingTraceRowsFromSummary } from "@/lib/quick-decision-summary-derive";
import { OPERATOR_LINK, OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import type { RunExplanationSummary } from "@/types/explanation";

export type EvidenceTrailTracePanelProps = {
  runId: string;
  onOpenGraphView?: () => void;
};

function useEvidenceTrailSummary(runId: string) {
  const scope = useOperatorScopeQueryKey();
  const staticSummary = runId.length > 0 ? tryStaticDemoExplanationSummary(runId) : null;
  const enabled = runId.length > 0 && staticSummary === null;
  const trace = createOperatorQueryHook<RunExplanationSummary>({
    queryKey: operatorQueryKeys.evidenceTrailTrace(scope, runId),
    enabled,
    staleTime: 0,
    // Avoid disabling caching entirely; keep data briefly to reduce refetching on quick remounts/focus.
    gcTime: 30_000,
    queryFn: async ({ signal }) => {
      try {
        const summary = await getRunExplanationSummary(runId, {
          scopeHeaders: {
            "x-tenant-id": scope.tenantId,
            "x-workspace-id": scope.workspaceId,
            "x-project-id": scope.projectId,
          },
          signal,
        });
        signal.throwIfAborted();
        return summary;
      } catch (error) {
        signal.throwIfAborted();
        const fallback = tryStaticDemoExplanationSummary(runId);
        if (fallback !== null) {
          return fallback;
        }
        throw error;
      }
    },
  });

  const effectiveSummary =
    staticSummary ?? (enabled && !trace.isError ? (trace.data ?? null) : null);

  return {
    rows: resolveFindingTraceRowsFromSummary(effectiveSummary),
    loading: enabled && trace.isPending,
    failure: enabled && trace.isError ? toApiLoadFailure(trace.error) : null,
  };
}

/** Loads finding-centric trace rows for the evidence trail table view. */
export function EvidenceTrailTracePanel(props: EvidenceTrailTracePanelProps) {
  const { runId, onOpenGraphView } = props;
  const runTrim = runId.trim();
  const { rows, loading, failure } = useEvidenceTrailSummary(runTrim);

  if (loading && rows.length === 0) {
    return (
      <OperatorLoadingNotice>
        <strong>Loading trace table</strong>
        <p className={cn("mt-2", OPERATOR_TYPOGRAPHY.body)}>Collecting finding provenance rows for this review.</p>
      </OperatorLoadingNotice>
    );
  }

  if (failure !== null && rows.length === 0) {
    const blockedReason = explainRunBlockedReason(failure);

    return (
      <div
        className={cn(
          "rounded-lg border border-neutral-200 bg-neutral-50/80 p-4 dark:border-neutral-700 dark:bg-neutral-900/40",
          OPERATOR_TYPOGRAPHY.body,
        )}
        role="status"
        data-testid="evidence-trail-trace-blocked"
      >
        <p className={cn("m-0", OPERATOR_TYPOGRAPHY.cardTitle)}>Trace table unavailable</p>
        <p className={cn("m-0 mt-1", OPERATOR_TYPOGRAPHY.helper)}>
          {blockedReason
            ?? "Explainability metadata could not be loaded for this review. Try graph view or open the review directly."}
        </p>
        {onOpenGraphView !== undefined ? (
          <button
            type="button"
            className={cn("mt-3", OPERATOR_LINK.step)}
            onClick={onOpenGraphView}
          >
            Open graph view
          </button>
        ) : null}
      </div>
    );
  }

  return (
    <EvidenceTrailBuyerTraceTable runId={runTrim} rows={rows} onOpenGraphView={onOpenGraphView} />
  );
}
