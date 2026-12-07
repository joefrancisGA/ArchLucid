"use client";
import { cn } from "@/lib/utils";
import { OPERATOR_BODY_INLINE_LINK_CLASS, OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";

import { useEffect, useState } from "react";
import Link from "next/link";

import { Card, CardContent, CardHeader, CardTitle } from "@/components/ui/card";
import { OperatorApiProblem } from "@/components/operator/OperatorApiProblem";
import { useArchitectureTelemetryRoiQuery } from "@/hooks/use-roi-dashboard-queries";
import { toApiLoadFailure } from "@/lib/api-load-failure";
import type { ApiLoadFailureState } from "@/lib/api-load-failure";
import { DEFAULT_LOADED_HOURLY_USD, formatHours, formatUsd, readStoredHourlyUsd } from "@/lib/roi-assumptions";

interface RoiTelemetry {
  totalRuns: number;
  totalHoursSaved: number;
  averageTimeToCommitMs: number;
}

const VALUE_REALIZATION_LOADING_STATUS = "Loading Value Realization metrics…";

const VALUE_REALIZATION_EMPTY_STATUS =
  "No credible value realization metrics yet. Finalize architecture packages to accumulate review telemetry, then revisit this panel.";

export function ValueRealizationDashboard() {
  const { data: telemetry, isPending, isError, error } = useArchitectureTelemetryRoiQuery();
  const failure: ApiLoadFailureState | null = isError ? toApiLoadFailure(error) : null;
  const [hourlyUsd, setHourlyUsd] = useState<number>(DEFAULT_LOADED_HOURLY_USD);

  useEffect(() => {
    setHourlyUsd(readStoredHourlyUsd());
  }, []);

  if (isPending) {
    return (
      <div
        role="status"
        aria-busy="true"
        aria-live="polite"
        data-testid="value-realization-loading"
        className={cn("text-neutral-500", OPERATOR_TYPOGRAPHY.body)}
      >
        {VALUE_REALIZATION_LOADING_STATUS}
      </div>
    );
  }

  if (failure) {
    return (
      <OperatorApiProblem
        problem={failure.problem}
        fallbackMessage={failure.message}
        correlationId={failure.correlationId}
      />
    );
  }

  if (!telemetry) {
    return null;
  }

  const rawHours = Number(telemetry.totalHoursSaved ?? 0);
  const safeHours = Number.isFinite(rawHours) && !Number.isNaN(rawHours) ? Math.max(0, rawHours) : 0;
  const totalReviewsRaw = Number(telemetry.totalRuns ?? 0);
  const totalReviews =
    Number.isFinite(totalReviewsRaw) &&
    !Number.isNaN(totalReviewsRaw) &&
    totalReviewsRaw > 0
      ? Math.floor(totalReviewsRaw)
      : 0;
  const avgMsRaw = telemetry.averageTimeToCommitMs;
  const avgMsParsed =
    typeof avgMsRaw === "string"
      ? Number.parseFloat(avgMsRaw)
      : typeof avgMsRaw === "number"
        ? avgMsRaw
        : Number.NaN;
  const avgMs =
    Number.isFinite(avgMsParsed) && !Number.isNaN(avgMsParsed) ? avgMsParsed : Number.NaN;
  const avgCommitMins =
    Number.isFinite(avgMs) && avgMs > 0 ? Math.max(1, Math.round(avgMs / 60000)) : null;
  const hasAvgCommit = avgCommitMins !== null;
  const hasAnyCredibleMetric = totalReviews >= 1 || safeHours > 0 || hasAvgCommit;

  if (!hasAnyCredibleMetric) {
    return (
      <Card className="mb-6" data-testid="value-realization-empty">
        <CardHeader>
          <CardTitle className="text-lg">Value Realization</CardTitle>
        </CardHeader>
        <CardContent>
          <p role="status" className={cn("m-0 text-neutral-600 dark:text-neutral-400", OPERATOR_TYPOGRAPHY.body)}>
            {VALUE_REALIZATION_EMPTY_STATUS}
          </p>
        </CardContent>
      </Card>
    );
  }

  const impliedUsd = safeHours > 0 && Number.isFinite(hourlyUsd) && !Number.isNaN(hourlyUsd) ? safeHours * hourlyUsd : 0;
  // Align with RoiTelemetryCard: whole-dollar rounding can show $0 below ~$0.50 — omit the dollar snapshot in that band.
  const showMeasuredRoiBlock =
    safeHours > 0 && Number.isFinite(impliedUsd) && !Number.isNaN(impliedUsd) && impliedUsd >= 0.5;

  return (
    <Card className="mb-6">
      <CardHeader>
        <CardTitle className="text-lg">Value Realization</CardTitle>
      </CardHeader>
      <CardContent className="space-y-4">
        <div className="grid grid-cols-1 gap-4 sm:grid-cols-3">
          <div className="rounded-lg border p-4 text-center">
            <p className={cn("text-neutral-500", OPERATOR_TYPOGRAPHY.body)}>Total reviews</p>
            <p className="text-2xl font-bold">{Number.isFinite(totalReviews) ? totalReviews : 0}</p>
          </div>
          <div className="rounded-lg border p-4 text-center">
            <p className={cn("text-neutral-500", OPERATOR_TYPOGRAPHY.body)}>Time saved (tenant model)</p>
            <p className="text-2xl font-bold text-al-text-primary">{formatHours(safeHours)}</p>
          </div>
          <div className="rounded-lg border p-4 text-center">
            <p className={cn("text-neutral-500", OPERATOR_TYPOGRAPHY.body)}>Avg time to finalize</p>
            <p className="text-2xl font-bold">
              {avgCommitMins !== null ? `${avgCommitMins} mins` : "Not enough data yet"}
            </p>
          </div>
        </div>
        {showMeasuredRoiBlock ? (
        <div className={cn("rounded-lg border border-dashed border-neutral-200 bg-neutral-50/80 p-3 dark:border-neutral-700 dark:bg-neutral-900/40", OPERATOR_TYPOGRAPHY.body)}>
          <p className="m-0 font-medium text-neutral-800 dark:text-neutral-100">Measured ROI snapshot</p>
          <p className="m-0 mt-1 text-neutral-600 dark:text-neutral-400">
            Hours come from persisted review telemetry (<span className={cn("font-mono", OPERATOR_TYPOGRAPHY.helper)}>EstimatedHoursSaved</span>{" "}
            per review). Implied spend uses the same loaded rate as the ROI page (
            <span className={cn("font-mono", OPERATOR_TYPOGRAPHY.helper)}>{formatUsd(hourlyUsd)}</span>
            /h from this browser unless you changed it under Value report → ROI).
          </p>
          <p className={cn("m-0 mt-2 font-mono font-semibold text-al-text-primary tabular-nums text-neutral-900 dark:text-neutral-50", OPERATOR_TYPOGRAPHY.cardTitle)}>
            ~{formatUsd(impliedUsd)}{" "}
            <span className={cn("font-normal text-neutral-500", OPERATOR_TYPOGRAPHY.body)}>estimated from hours × your loaded rate</span>
          </p>
          <p className="m-0 mt-2">
            <Link
              href="/insights/roi-summary"
              className={OPERATOR_BODY_INLINE_LINK_CLASS}
            >
              Open ROI assumptions &amp; sensitivity →
            </Link>
          </p>
        </div>
        ) : null}
      </CardContent>
    </Card>
  );
}
