import type { ReactNode } from "react";

import { AMOUNT_NOT_RETURNED } from "@/lib/amount-display-copy";

export type SponsorRoiSavingsTrendPoint = {
  readonly snapshotUtc: string;
  readonly totalEstimatedUsdSavings: number | null;
  readonly savingsTooltipSuffix?: string | null;
};

export type SponsorRoiSavingsTrendSvgChartProps = {
  readonly points: SponsorRoiSavingsTrendPoint[];
  readonly chartHeightPx?: number;
};

const CHART_WIDTH = 400;
const CHART_HEIGHT_DEFAULT = 160;
const PADDING_LEFT = 44;
const PADDING_RIGHT = 8;
const PADDING_TOP = 8;
const PADDING_BOTTOM = 28;

function formatMonthLabel(isoUtc: string): string {
  const date = new Date(isoUtc);

  if (Number.isNaN(date.getTime())) {
    return "Date not readable";
  }

  return date.toLocaleDateString(undefined, { month: "short", year: "2-digit", timeZone: "UTC" });
}

function formatUsdTooltip(value: number | null, monthLabel: string): string {
  if (value === null || !Number.isFinite(value)) {
    return `${AMOUNT_NOT_RETURNED} — ${monthLabel}`;
  }

  const rounded = Math.round(Math.abs(value)).toLocaleString();

  return `${value < 0 ? "-" : ""}$${rounded} — ${monthLabel}`;
}

function buildYAxisTicks(minValue: number, maxValue: number): number[] {
  const step = (maxValue - minValue) / 3;
  const ticks = Array.from({ length: 4 }, (_, i) => Math.round(minValue + step * i));

  if (!ticks.includes(0)) {
    ticks.push(0);
    ticks.sort((a, b) => a - b);
  }

  return ticks;
}

function formatYAxisLabel(value: number): string {
  const sign = value < 0 ? "-" : "";
  const amount = Math.abs(value);

  if (amount >= 1_000_000) {
    return `${sign}$${(amount / 1_000_000).toFixed(1)}M`;
  }

  if (amount >= 1_000) {
    return `${sign}$${Math.round(amount / 1_000)}k`;
  }

  return `${sign}$${amount}`;
}

/** Inline SVG bar chart for sponsor ROI savings trend (TB-245). */
export function SponsorRoiSavingsTrendSvgChart(props: SponsorRoiSavingsTrendSvgChartProps): ReactNode {
  const { points, chartHeightPx = CHART_HEIGHT_DEFAULT } = props;

  if (points.length === 0) {
    return null;
  }

  const finiteSavings = points
    .map((point) => point.totalEstimatedUsdSavings)
    .filter((value): value is number => typeof value === "number" && Number.isFinite(value));
  const minSavings = Math.floor(Math.min(...finiteSavings, 0));
  const maxSavings = Math.max(Math.ceil(Math.max(...finiteSavings, 0)), minSavings + 3);
  const savingsRange = maxSavings - minSavings;
  const yTicks = buildYAxisTicks(minSavings, maxSavings);
  const plotWidth = CHART_WIDTH - PADDING_LEFT - PADDING_RIGHT;
  const plotHeight = chartHeightPx - PADDING_TOP - PADDING_BOTTOM;
  const zeroY = PADDING_TOP + plotHeight - ((0 - minSavings) / savingsRange) * plotHeight;
  const barSlotWidth = plotWidth / points.length;
  const barWidth = Math.max(12, Math.min(32, barSlotWidth * 0.6));

  return (
    <svg
      viewBox={`0 0 ${CHART_WIDTH} ${chartHeightPx}`}
      className="min-h-[160px] w-full"
      role="img"
      aria-label="Estimated USD savings by month"
      data-testid="exec-roi-trend-svg-chart"
    >
      {yTicks.map((tick) => {
        const yRatio = (tick - minSavings) / savingsRange;
        const y = PADDING_TOP + plotHeight - yRatio * plotHeight;

        return (
          <g key={`y-tick-${tick}`}>
            <line
              x1={PADDING_LEFT}
              x2={CHART_WIDTH - PADDING_RIGHT}
              y1={y}
              y2={y}
              className="stroke-neutral-200 dark:stroke-neutral-700"
              strokeWidth={1}
            />
            <text
              x={PADDING_LEFT - 6}
              y={y + 4}
              textAnchor="end"
              className="fill-neutral-500 text-[9px] dark:fill-neutral-400"
            >
              {formatYAxisLabel(tick)}
            </text>
          </g>
        );
      })}
      {points.map((point, index) => {
        const monthLabel = formatMonthLabel(point.snapshotUtc);
        const value = point.totalEstimatedUsdSavings;
        const savings = typeof value === "number" && Number.isFinite(value) ? value : 0;
        const barHeight = (Math.abs(savings) / savingsRange) * plotHeight;
        const centerX = PADDING_LEFT + barSlotWidth * index + barSlotWidth / 2;
        const x = centerX - barWidth / 2;
        const y = savings < 0 ? zeroY : zeroY - barHeight;

        return (
          <g key={point.snapshotUtc}>
            <title>
              {formatUsdTooltip(point.totalEstimatedUsdSavings, monthLabel)}
              {point.savingsTooltipSuffix ? ` · ${point.savingsTooltipSuffix}` : ""}
            </title>
            <rect
              x={x}
              y={y}
              width={barWidth}
              height={barHeight}
              rx={2}
              className={savings < 0 ? "fill-rose-500/85" : "fill-emerald-500/85"}
              data-testid="exec-roi-trend-svg-bar"
            />
            <text
              x={centerX}
              y={chartHeightPx - 6}
              textAnchor="middle"
              className="fill-neutral-500 text-[9px] dark:fill-neutral-400"
            >
              {monthLabel}
            </text>
          </g>
        );
      })}
    </svg>
  );
}
