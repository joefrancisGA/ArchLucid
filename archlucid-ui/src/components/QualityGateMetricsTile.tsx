"use client";

import { cn } from "@/lib/utils";

import { Card, CardContent, CardHeader } from "@/components/ui/card";
import { StatusTag } from "@/components/ui/status-tag";
import { useOperatorAiQualitySnapshotQuery } from "@/hooks/use-operator-ai-quality-snapshot-query";
import { OPERATOR_TYPOGRAPHY, type EnterpriseStatusKind } from "@/lib/design-tokens";
import {
  dispositionLabel,
  type OperatorAiQualitySnapshotDisposition,
} from "@/lib/operator/operator-ai-quality-snapshot";
import { BUYER_SPONSOR_SUMMARY_VOCABULARY } from "@/lib/vocabulary/buyer-surface-vocabulary";

function formatMetric(value: number | null | undefined, digits: number): string {
  if (value === null || value === undefined || !Number.isFinite(value)) {
    return "Not returned";
  }

  return value.toFixed(digits);
}

function resolveQualityGateStatusKind(
  disposition: OperatorAiQualitySnapshotDisposition,
  surface: QualityGateMetricsTileProps["surface"],
): EnterpriseStatusKind {
  switch (disposition) {
    case "PASS":
      // FC-46: sponsor dashboard must not map offline retrieval PASS to workflow Ready.
      return surface === "sponsor" ? "neutral" : "ready";
    case "WARN":
      return "needs-attention";
    case "NOT_GENERATED":
      return "draft";
    default: {
      const exhaustive: never = disposition;

      return exhaustive;
    }
  }
}

/** Dashboard tile: offline retrieval + quality snapshot metrics for operators. */
export type QualityGateMetricsTileProps = {
  readonly surface?: "operator" | "sponsor";
};

export function QualityGateMetricsTile({ surface = "operator" }: QualityGateMetricsTileProps): React.JSX.Element {
  const { data: snapshot, isPending } = useOperatorAiQualitySnapshotQuery();
  const recall = snapshot?.retrievalIr.meanRecallAt5 ?? null;
  const mrr = snapshot?.retrievalIr.meanMrr ?? null;
  const executiveSurface = surface === "sponsor";
  const metricsPending = isPending;

  return (
    <Card data-testid="quality-gate-metrics-tile" aria-busy={metricsPending || undefined}>
      <CardHeader className="pb-2">
        <div className="flex flex-wrap items-center gap-2">
          <h2 className={`m-0 ${OPERATOR_TYPOGRAPHY.sectionTitle}`}>
            {executiveSurface ? "Evidence retrieval quality" : "AI quality metrics"}
          </h2>
          {snapshot !== null && snapshot !== undefined ? (
            <StatusTag
              kind={resolveQualityGateStatusKind(snapshot.disposition, surface)}
              label={dispositionLabel(snapshot.disposition)}
            />
          ) : null}
        </div>
        {executiveSurface ? (
          <p className={cn("m-0 mt-1 text-neutral-600 dark:text-neutral-400", OPERATOR_TYPOGRAPHY.helper)}>
            {BUYER_SPONSOR_SUMMARY_VOCABULARY.sqlBackupRegionVerificationMetric.platformScopeNote}
          </p>
        ) : null}
      </CardHeader>
      <CardContent className={cn("grid gap-3 sm:grid-cols-2", OPERATOR_TYPOGRAPHY.body)}>
        {metricsPending ? (
          <p className="m-0 sm:col-span-2 text-neutral-500 dark:text-neutral-400" data-testid="quality-gate-metrics-tile-loading" role="status">
            Loading quality metrics…
          </p>
        ) : (
          <>
            <div>
              <p className={cn("m-0 text-neutral-500", OPERATOR_TYPOGRAPHY.helper)}>
                {executiveSurface ? "Retrieval accuracy (top results)" : "Mean recall@5 (golden cohort)"}
              </p>
              <p className="m-0 font-mono text-lg text-neutral-900 dark:text-neutral-100">{formatMetric(recall, 4)}</p>
            </div>
            <div>
              <p className={cn("m-0 text-neutral-500", OPERATOR_TYPOGRAPHY.helper)}>
                {executiveSurface ? "Rank quality" : "Mean MRR"}
              </p>
              <p className="m-0 font-mono text-lg text-neutral-900 dark:text-neutral-100">{formatMetric(mrr, 4)}</p>
            </div>
          </>
        )}
      </CardContent>
    </Card>
  );
}
