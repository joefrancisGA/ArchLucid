"use client";

import { cn } from "@/lib/utils";
import { useMemo } from "react";
import { usePathname, useSearchParams } from "next/navigation";

import { RefreshButton } from "@/components/ui/refresh-button";
import { FilterChip } from "@/components/ui/filter-chip";
import { FilterChipGroup } from "@/components/ui/filter-chip-group";
import { Card, CardContent, CardHeader, CardTitle } from "@/components/ui/card";
import type { AiUsageDailyMetric } from "@/lib/ai-usage-dashboard-model";
import {
  dailyMetricAccessibleSummary,
  dailyMetricValue,
} from "@/lib/ai-usage-dashboard-model";
import type { LlmCostDailyBucket } from "@/lib/llm-cost-reporting";
import { hasLlmUsageInDailyBuckets } from "@/lib/llm-cost-reporting-display-labels";
import { formatCostReportingEstimatedUsd } from "@/app/(operator)/administration/ai-usage/_sections/cost-reporting-page-helpers";
import { OPERATOR_CARD, OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { buyerFilterChipClass } from "@/lib/buyer/buyer-shell-home-present";
import {
  aiUsageDailyMetricHrefFromSearch,
  parseAiUsageDailyMetricFromSearch,
} from "@/lib/administration/ai-usage-daily-metric-url";
import {
  aiUsageDailyRangeHrefFromSearch,
  parseAiUsageDailyRangeFromSearch,
} from "@/lib/administration/ai-usage-daily-range-url";
import { AiUsageSectionState } from "./AiUsageSectionState";

type Props = {
  readonly daily: readonly LlmCostDailyBucket[];
  readonly currency: string;
  readonly state: import("@/lib/ai-usage-dashboard-model").AiUsageSectionLoadState;
  readonly onRefresh?: () => void;
};

const METRIC_OPTIONS: readonly { readonly id: AiUsageDailyMetric; readonly label: string }[] = [
  { id: "cost", label: "Cost" },
  { id: "tokens", label: "Tokens" },
  { id: "operations", label: "AI operations" },
  { id: "requests", label: "Requests" },
];

function formatBucketLabel(isoUtc: string): string {
  const date = new Date(isoUtc);

  if (Number.isNaN(date.getTime())) {
    return "Date not readable";
  }

  return `${String(date.getUTCMonth() + 1).padStart(2, "0")}/${String(date.getUTCDate()).padStart(2, "0")}`;
}

function formatMetricValue(metric: AiUsageDailyMetric, value: number | null, currency: string): string {
  if (value === null) {
    return "Not returned";
  }

  if (metric === "cost") {
    return formatCostReportingEstimatedUsd(value, currency);
  }

  return value.toLocaleString();
}

export function AiUsageDailyUsagePanel(props: Props) {
  const pathname = usePathname() ?? "";
  const searchParams = useSearchParams();
  const currentSearch = searchParams.toString();
  const metric = parseAiUsageDailyMetricFromSearch(searchParams.get("metric"));
  const range = parseAiUsageDailyRangeFromSearch(searchParams.get("range"));
  const hasUsage = hasLlmUsageInDailyBuckets(props.daily);

  const dailyBuckets = useMemo(() => {
    if (range === "30d") {
      return props.daily;
    }

    return props.daily.slice(-7);
  }, [props.daily, range]);

  const chart = useMemo(() => {
    if (!hasUsage) {
      return null;
    }

    const values = dailyBuckets.map((bucket) => dailyMetricValue(bucket, metric));
    const numericValues = values.filter((value): value is number => value !== null);
    const maxValue = Math.max(...numericValues, metric === "cost" ? 0.01 : 1);
    const barMaxPx = 120;
    const accessibleSummary = dailyMetricAccessibleSummary(dailyBuckets, metric, props.currency);

    return (
      <>
        <p className="sr-only" data-testid="ai-usage-daily-chart-summary">
          {accessibleSummary}
        </p>
        <div
          className="flex gap-1 border-b border-neutral-200 pb-1 dark:border-neutral-700"
          role="img"
          aria-label={accessibleSummary}
        >
          {dailyBuckets.map((point, index) => {
            const value = values[index] ?? null;
            const barPx =
              value === null || value === 0 ? 0 : Math.max(2, (value / maxValue) * barMaxPx);
            const isSpike = value !== null && value === maxValue && value > 0;
            const title = `${formatBucketLabel(point.bucketUtc)}: ${formatMetricValue(metric, value, props.currency)}`;

            return (
              <div
                key={point.bucketUtc}
                className="flex min-h-[144px] min-w-0 flex-1 flex-col items-center justify-end gap-1"
                tabIndex={0}
                aria-label={title}
              >
                <div
                  className={cn(
                    "w-full max-w-[2rem] rounded-t",
                    isSpike ? "bg-amber-600/90 dark:bg-amber-400/90" : "bg-teal-700/90 dark:bg-teal-500/90",
                  )}
                  style={{ height: barPx }}
                />
                <span className={cn("truncate text-neutral-500 dark:text-neutral-400", OPERATOR_TYPOGRAPHY.badge)}>
                  {formatBucketLabel(point.bucketUtc)}
                </span>
              </div>
            );
          })}
        </div>
      </>
    );
  }, [dailyBuckets, hasUsage, metric, props.currency]);

  const rangeOptions: readonly { readonly id: "7d" | "30d"; readonly label: string }[] = [
    { id: "7d", label: "Last 7 days" },
    { id: "30d", label: "Last 30 days" },
  ];

  return (
    <Card data-testid="ai-usage-daily-usage-panel">
      <CardHeader className={OPERATOR_CARD.header}>
        <div className="flex flex-wrap items-start justify-between gap-3">
          <div>
            <CardTitle className={OPERATOR_TYPOGRAPHY.cardTitle}>
              Daily AI usage ({range === "7d" ? "last 7 days" : "last 30 days"})
            </CardTitle>
            <p className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}>
              Rolling {range === "7d" ? "7-day" : "30-day"} trend for this workspace. Hover or focus bars for daily totals.
            </p>
          </div>
          <div className="flex flex-col items-end gap-2">
            <FilterChipGroup aria-label="Daily usage date range" className="flex flex-wrap justify-end gap-1">
              {rangeOptions.map((option) => (
                <FilterChip
                  key={option.id}
                  href={aiUsageDailyRangeHrefFromSearch(currentSearch, option.id, pathname)}
                  scroll={false}
                  className={buyerFilterChipClass(range === option.id, false)}
                  aria-current={range === option.id ? "page" : undefined}
                  aria-label={`Daily usage range: ${option.label}`}
                >
                  {option.label}
                </FilterChip>
              ))}
            </FilterChipGroup>
            <FilterChipGroup aria-label="Daily usage metric" className="flex flex-wrap justify-end gap-1">
            {METRIC_OPTIONS.map((option) => (
              <FilterChip
                key={option.id}
                href={aiUsageDailyMetricHrefFromSearch(currentSearch, option.id, pathname)}
                scroll={false}
                className={buyerFilterChipClass(metric === option.id, false)}
                aria-current={metric === option.id ? "page" : undefined}
                aria-label={`Daily usage metric: ${option.label}`}
              >
                {option.label}
              </FilterChip>
            ))}
          </FilterChipGroup>
          </div>
        </div>
      </CardHeader>
      <CardContent className={cn(OPERATOR_CARD.content, "space-y-3")}>
        <AiUsageSectionState
          state={props.state}
          title="daily usage"
          testId="ai-usage-daily-usage-state"
          emptyTitle={range === "7d" ? "No AI usage in the last 7 days" : "No AI usage in the last 30 days"}
          emptyDescription={
            range === "7d"
              ? "No AI usage has been recorded in the last 7 days. Daily totals will appear after reviews, evidence checks, or Q&A workflows run."
              : "No AI usage has been recorded for this billing period. Daily totals will appear after reviews, evidence checks, or Q&A workflows run."
          }
          errorMessage="Could not load daily usage reporting."
        >
          {chart}
          {props.onRefresh !== undefined ? (
            <RefreshButton onClick={() => void props.onRefresh?.()} />
          ) : null}
        </AiUsageSectionState>
      </CardContent>
    </Card>
  );
}
