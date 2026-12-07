import type { ProductLineId } from "@/lib/product-line/product-line-id";
import { remediationFactoryCriticalExposureHref } from "@/lib/remediation-factory/remediation-factory-critical-exposure-href";
import { remediationFactoryOpenFindingsHref } from "@/lib/remediation-factory/remediation-factory-open-findings-href";
import {
  formatRemediationFactoryPercentPoints,
} from "@/lib/remediation-factory/remediation-factory-percent-format";
import type { RemediationFactoryMetrics } from "@/lib/remediation-factory-types";
import { formatRemediationFactoryFixedDecimal } from "@/lib/remediation-factory/remediation-factory-fixed-decimal";
import { parseFiniteNumber, parseNonNegativeFiniteNumber } from "@/lib/parse-finite-number";

export type RemediationFactoryMetricTile = {
  readonly id: string;
  readonly label: string;
  readonly scopeLine?: string;
  readonly windowLine?: string;
  readonly ruleLine?: string;
  readonly value: string | null;
  readonly valueFootnote?: string | null;
  readonly href?: string;
};

const WORKSPACE_SCOPE = "Operational security · this workspace";
const METRICS_WINDOW = "Rolling 7-day window";
/** Factory critical exposure counts severity critical, or exposure high or critical. */
/** The executive open count is the factory metric. The findings queue filter open can list other rows. */
export const REMEDIATION_FACTORY_OPEN_FINDINGS_LINK_NOTE =
  "This number is the factory metrics count. The link opens the findings queue, which can list a different set." as const;
export const REMEDIATION_FACTORY_CRITICAL_EXPOSURE_POPULATION =
  "critical severity, or high or critical exposure" as const;
/** Queue filter critical-error is severity critical or error. It does not use exposure. */
export const REMEDIATION_FACTORY_CRITICAL_EXPOSURE_LINK_NOTE =
  "The link opens the findings queue on critical and error severity. That filter does not use exposure." as const;
/** Exceptions expire inside this forward window. The metrics service uses 14 days, not the rolling lookback above. */
export const REMEDIATION_FACTORY_EXCEPTIONS_EXPIRING_WINDOW = "Next 14 days";
/** Recurred means a closed finding was ingested as open again. That close is a finding status, not a verified remediation instance. */
export const REMEDIATION_FACTORY_RECURRENCE_SNAPSHOT =
  "Current snapshot — findings that were closed and then reported open again and are still recurred" as const;
/** Table scope for the same snapshot. The count is not a rolling 7-day window. */
export const REMEDIATION_FACTORY_RECURRENCE_SCOPE_SENTENCE =
  "Findings that were closed and then reported open again and are still recurred. They are included in the open findings count. Not a rolling 7-day window." as const;
/** Exact pattern matches divided by open findings. This percent does not use the prioritization rule. */
export const REMEDIATION_FACTORY_PATTERN_EXACT_POPULATION =
  "Share of open findings whose pattern matched exactly." as const;
/** Automated or semi-automated remediation instances divided by all instances in scope. */
export const REMEDIATION_FACTORY_AUTOMATION_POPULATION =
  "Share of remediation instances that are automated or semi-automated." as const;
/** Created this week excludes status Informational, so those findings are not the opened side of net burn. */
export const REMEDIATION_FACTORY_NET_BURN_INFORMATIONAL_EXCLUSION =
  "Informational findings are not counted as opened." as const;
const PRIORITIZATION_RULE = "Remediation prioritization rule IE15-priority-v1";


/** Both weekly counts are whole numbers, and they are not this net burn. */
function netBurnWeeklyCountsDisagree(
  metricsLoaded: boolean,
  metrics: RemediationFactoryMetrics | undefined,
): boolean {
  if (!metricsLoaded || metrics === undefined) {
    return false;
  }

  const created = parseNonNegativeFiniteNumber(metrics.createdThisWeek);
  const remediated = parseNonNegativeFiniteNumber(metrics.remediatedThisWeek);

  if (created === null || remediated === null || !Number.isInteger(created) || !Number.isInteger(remediated)) {
    return false;
  }

  const netBurn = parseFiniteNumber(metrics.netBurn);

  if (netBurn === null || !Number.isInteger(netBurn)) {
    return false;
  }

  return created - remediated !== netBurn;
}

/** The line is the two sides of net burn. Hide it when those sides do not add up to the figure. */
export function remediationFactoryNetBurnWeeklyLine(
  metrics: RemediationFactoryMetrics | null | undefined,
): string | null {
  if (metrics == null) {
    return null;
  }

  const created = parseNonNegativeFiniteNumber(metrics.createdThisWeek);
  const remediated = parseNonNegativeFiniteNumber(metrics.remediatedThisWeek);

  if (created === null || remediated === null || !Number.isInteger(created) || !Number.isInteger(remediated)) {
    return null;
  }

  const netBurn = parseFiniteNumber(metrics.netBurn);

  if (netBurn === null || !Number.isInteger(netBurn)) {
    return null;
  }

  if (created - remediated !== netBurn) {
    return null;
  }

  // RemediatedThisWeek counts instance rows by VerifiedUtc, not ClosedUtc. One finding can have more than one instance.
  return `Created ${created} findings · Verified ${remediated} instances`;
}

function netBurnWeeklyFootnoteWhenLoaded(
  metricsLoaded: boolean,
  metrics: RemediationFactoryMetrics | undefined,
): string | null {
  if (!metricsLoaded) {
    return null;
  }

  return remediationFactoryNetBurnWeeklyLine(metrics);
}

/** Expiring soon is the part of the active snapshot that expires inside the forward window. */
export function remediationFactoryExceptionsExpiringLine(
  active: number | null,
  expiringSoon: number | null,
): string | null {
  if (active === null || expiringSoon === null || !Number.isInteger(active) || !Number.isInteger(expiringSoon)) {
    return null;
  }

  if (expiringSoon > active) {
    return null;
  }

  return `${REMEDIATION_FACTORY_EXCEPTIONS_EXPIRING_WINDOW} · ${expiringSoon} expiring soon`;
}

function exceptionsExpiringFootnoteWhenLoaded(
  metricsLoaded: boolean,
  metrics: RemediationFactoryMetrics | undefined,
): string | null {
  if (!metricsLoaded || metrics === undefined) {
    return null;
  }

  const active = parseNonNegativeFiniteNumber(metrics.exceptionsActive);
  const expiringSoon = parseNonNegativeFiniteNumber(metrics.exceptionsExpiringSoon);

  return remediationFactoryExceptionsExpiringLine(active, expiringSoon);
}
export function buildRemediationFactoryExecutiveMetricTiles(
  metrics: RemediationFactoryMetrics | undefined,
  metricsLoaded: boolean,
  productLine: ProductLineId = "architecture",
): readonly RemediationFactoryMetricTile[] {
  const openFindingsHref = remediationFactoryOpenFindingsHref(productLine);
  const netBurn = metricsLoaded
    ? (() => {
        const normalized = parseFiniteNumber(metrics?.netBurn);

        if (normalized === null || !Number.isInteger(normalized)) {
          return null;
        }

        return normalized;
      })()
    : null;

  function formatCount(value: number | undefined): string | null {
    if (!metricsLoaded || metrics === undefined) {
      return null;
    }

    if (value === undefined) {
      return null;
    }

    const normalized = parseNonNegativeFiniteNumber(value);

    if (normalized === null || !Number.isInteger(normalized)) {
      return null;
    }

    return String(normalized);
  }

  function formatDecimal(value: number | undefined, digits = 2): string | null {
    if (!metricsLoaded || metrics === undefined || value === undefined) {
      return null;
    }

    const normalized = parseNonNegativeFiniteNumber(value);

    return normalized === null ? null : formatRemediationFactoryFixedDecimal(normalized, digits);
  }


  function formatPercentPoints(value: number | undefined): string | null {
    if (!metricsLoaded || metrics === undefined || value === undefined) {
      return null;
    }

    const normalized = parseNonNegativeFiniteNumber(value);

    return normalized === null ? null : formatRemediationFactoryPercentPoints(normalized);
  }

  

  function metricTileChromeWhenLoaded(line: string): string | undefined {
    return metricsLoaded ? line : undefined;
  }

  function windowLineWhenLoaded(line: string): string | undefined {
    return metricTileChromeWhenLoaded(line);
  }

  function scopeLineWhenLoaded(line: string): string | undefined {
    return metricTileChromeWhenLoaded(line);
  }

  const criticalExposureValue = formatCount(metrics?.criticalExposureCount);
  const openFindingsFactoryValue = formatCount(metrics?.openFindings);
  const riskWeightedOpenValue = formatDecimal(metrics?.riskWeightedOpen, 2);
  const patternExactPercentValue = formatPercentPoints(metrics?.patternCoverageExactMatchPercent);
  const automationPercentValue = formatPercentPoints(metrics?.automationPercent);
  const recurrenceCountValue = formatCount(metrics?.recurrenceCount);
  const exceptionsActiveValue = formatCount(metrics?.exceptionsActive);
  const averageAgeValue = formatDecimal(metrics?.averageAgeDays, 1);

  return [
    {
      // The metrics payload has no separate queue count, so this linked tile shows the factory count.
      id: "open-findings-queue",
      label: "Open findings (factory count)",
      scopeLine:
        openFindingsFactoryValue !== null ? scopeLineWhenLoaded(WORKSPACE_SCOPE) : undefined,
      windowLine:
        openFindingsFactoryValue !== null
          ? windowLineWhenLoaded(REMEDIATION_FACTORY_OPEN_FINDINGS_LINK_NOTE)
          : undefined,
      value: openFindingsFactoryValue,
      href: openFindingsFactoryValue !== null ? openFindingsHref : undefined,
    },
    {
      id: "open-findings-factory",
      label: "Open findings (factory metrics)",
      scopeLine:
        openFindingsFactoryValue !== null ? scopeLineWhenLoaded(WORKSPACE_SCOPE) : undefined,
      // Open count is status Open or Recurred. IE15-priority-v1 is the risk-weighted sum, not this count.
      valueFootnote:
        metricsLoaded && openFindingsFactoryValue !== null
          ? "Factory metrics API count. The linked tile shows this same count."
          : null,
      value: openFindingsFactoryValue,
    },
    {
      id: "risk-weighted-open",
      label: "Risk-weighted open",
      scopeLine:
        riskWeightedOpenValue !== null ? scopeLineWhenLoaded(WORKSPACE_SCOPE) : undefined,
      ruleLine:
        metricsLoaded && riskWeightedOpenValue !== null
          ? `${PRIORITIZATION_RULE} · weighted sum, not a finding count`
          : undefined,
      value: riskWeightedOpenValue,
    },
    {
      id: "critical-exposure",
      label: "Critical exposure",
      scopeLine:
        criticalExposureValue !== null ? scopeLineWhenLoaded(WORKSPACE_SCOPE) : undefined,
      windowLine:
        criticalExposureValue !== null
          ? windowLineWhenLoaded(
              REMEDIATION_FACTORY_CRITICAL_EXPOSURE_LINK_NOTE,
            )
          : undefined,
      valueFootnote:
        !metricsLoaded || metrics == null
          ? null
          : criticalExposureValue === "0"
            ? `No open findings with ${REMEDIATION_FACTORY_CRITICAL_EXPOSURE_POPULATION} in this metric.`
            : null,
      value: criticalExposureValue,
      href:
        criticalExposureValue !== null
          ? remediationFactoryCriticalExposureHref(productLine)
          : undefined,
    },
    {
      id: "recurrence",
      label: "Recurrence",
      scopeLine:
        recurrenceCountValue !== null ? scopeLineWhenLoaded(WORKSPACE_SCOPE) : undefined,
      windowLine:
        recurrenceCountValue !== null
          ? windowLineWhenLoaded(REMEDIATION_FACTORY_RECURRENCE_SNAPSHOT)
          : undefined,
      value: recurrenceCountValue,
    },
    {
      id: "net-burn",
      label: "Net burn (7d)",
      scopeLine: netBurn !== null ? scopeLineWhenLoaded(WORKSPACE_SCOPE) : undefined,
      windowLine:
        netBurn !== null
          ? windowLineWhenLoaded(
              netBurnWeeklyCountsDisagree(metricsLoaded, metrics)
                ? `${METRICS_WINDOW} · not cloud spend`
                : `${METRICS_WINDOW} · findings opened minus remediation instances verified — not cloud spend. ${REMEDIATION_FACTORY_NET_BURN_INFORMATIONAL_EXCLUSION}`,
            )
          : undefined,
      valueFootnote:
        netBurn === null ? null : netBurnWeeklyFootnoteWhenLoaded(metricsLoaded, metrics),
      value: netBurn === null ? null : String(netBurn),
    },
    {
      id: "pattern-exact",
      label: "Pattern exact match %",
      scopeLine:
        patternExactPercentValue !== null ? scopeLineWhenLoaded(WORKSPACE_SCOPE) : undefined,
      windowLine:
        patternExactPercentValue !== null
          ? windowLineWhenLoaded(REMEDIATION_FACTORY_PATTERN_EXACT_POPULATION)
          : undefined,
      value: patternExactPercentValue,
    },
    {
      id: "automation",
      label: "Automation %",
      scopeLine:
        automationPercentValue !== null ? scopeLineWhenLoaded(WORKSPACE_SCOPE) : undefined,
      windowLine:
        automationPercentValue !== null
          ? windowLineWhenLoaded(REMEDIATION_FACTORY_AUTOMATION_POPULATION)
          : undefined,
      value: automationPercentValue,
    },
    {
      id: "exceptions-active",
      label: "Exceptions active",
      scopeLine:
        exceptionsActiveValue !== null ? scopeLineWhenLoaded(WORKSPACE_SCOPE) : undefined,
      windowLine:
        exceptionsActiveValue !== null
          ? windowLineWhenLoaded("Current snapshot — not the 7-day window")
          : undefined,
      valueFootnote: exceptionsExpiringFootnoteWhenLoaded(metricsLoaded, metrics),
      value: exceptionsActiveValue,
    },
    {
      id: "avg-age",
      label: "Average age (days)",
      scopeLine: averageAgeValue !== null ? scopeLineWhenLoaded(WORKSPACE_SCOPE) : undefined,
      value: averageAgeValue,
    },
  ];
}
