import type { ProductLineId } from "@/lib/product-line/product-line-id";
import { remediationFactoryCriticalExposureHref } from "@/lib/remediation-factory/remediation-factory-critical-exposure-href";
import { buildGovernanceFindingsQueueHref } from "@/lib/metric-count-presentation";
import type { RemediationFactoryMetrics } from "@/lib/remediation-factory-types";
import { formatRemediationFactoryFixedDecimal } from "@/lib/remediation-factory/remediation-factory-fixed-decimal";
import { REMEDIATION_FACTORY_AUTOMATION_POPULATION, REMEDIATION_FACTORY_CRITICAL_EXPOSURE_LINK_NOTE, REMEDIATION_FACTORY_CRITICAL_EXPOSURE_POPULATION, REMEDIATION_FACTORY_NET_BURN_INFORMATIONAL_EXCLUSION, REMEDIATION_FACTORY_OPEN_FINDINGS_LINK_NOTE, REMEDIATION_FACTORY_PATTERN_EXACT_POPULATION, REMEDIATION_FACTORY_RECURRENCE_SCOPE_SENTENCE, remediationFactoryExceptionsExpiringLine, remediationFactoryNetBurnWeeklyLine } from "@/lib/remediation-factory/remediation-factory-metrics-presentation";
import { parseFiniteNumber, parseNonNegativeFiniteNumber } from "@/lib/parse-finite-number";
import {
  formatRemediationFactoryPercentPoints,
  REMEDIATION_FACTORY_PERCENT_POPULATION_LINE,
} from "@/lib/remediation-factory/remediation-factory-percent-format";
import {
  REVIEW_SCORECARD_EMPTY_VALUE,
  REVIEW_SCORECARD_NOT_MEASURED_LABEL,
} from "@/lib/pilot-scorecard-present";

const WORKSPACE_METRICS_SCOPE = "Operational security · this workspace";

export const REMEDIATION_FACTORY_EXECUTIVE_METRICS_TITLE = "Executive remediation metrics" as const;

// Risk-weighted open is a score sum, and automation is a share of instances.
export const REMEDIATION_FACTORY_METRICS_MEASUREMENT_TITLE = "How these figures are measured" as const;

// The week count includes verified instances, not only status Closed.
export const REMEDIATION_FACTORY_METRICS_MEASUREMENT_BODY =
  `Open findings uses the factory metrics count. The governance queue can count open rows differently. Risk-weighted open uses remediation prioritization rule IE15-priority-v1. Net burn is findings opened minus remediation instances verified in the past seven days. ${REMEDIATION_FACTORY_NET_BURN_INFORMATIONAL_EXCLUSION} It is not cloud spend.` as const;

// The factory open count includes status Open and status Recurred.
export const REMEDIATION_FACTORY_OPEN_FINDINGS_HELPER = "SecureNow findings that are still open, including findings that are still recurred." as const;

// Each open or recurred finding contributes a prioritization score from 0 to 1. This figure adds those scores.
export const REMEDIATION_FACTORY_RISK_WEIGHTED_HELPER =
  "Weighted sum of prioritization scores for those open findings. Not a finding count or a percentage." as const;

export const REMEDIATION_FACTORY_CRITICAL_EXPOSURE_HELPER = `Open findings with ${REMEDIATION_FACTORY_CRITICAL_EXPOSURE_POPULATION}.` as const;

// weekStart is utcNow minus seven days, so this window is already in the past.
export const REMEDIATION_FACTORY_NET_BURN_HELPER =
  `Findings opened minus remediation instances verified in the past seven days. ${REMEDIATION_FACTORY_NET_BURN_INFORMATIONAL_EXCLUSION}` as const;

export const REMEDIATION_FACTORY_PATTERN_EXACT_HELPER =
  REMEDIATION_FACTORY_PATTERN_EXACT_POPULATION;

export const REMEDIATION_FACTORY_AUTOMATION_HELPER =
  REMEDIATION_FACTORY_AUTOMATION_POPULATION;

export const REMEDIATION_FACTORY_EXCEPTIONS_HELPER = "Risk exceptions still in force." as const;

// Average age is DATEDIFF from FirstObservedUtc. Recurrence does not reset that clock.
export const REMEDIATION_FACTORY_AVERAGE_AGE_HELPER =
  "Average age of the open findings since they were first observed, in days." as const;

// Automation and exceptions are not counts of open findings, so the header must not say every figure is.
export const REMEDIATION_FACTORY_EXECUTIVE_METRICS_SCOPE =
  "Workspace figures. Not every figure is a count of open findings. Automation is a share of remediation instances. Exceptions are risk exceptions." as const;

export type RemediationFactoryMetricState = "measured" | "measuredZero" | "notMeasured";

export type RemediationFactoryMetricPresentation = {
  readonly displayValue: string;
  readonly scopeNote: string;
  readonly state: RemediationFactoryMetricState;
  readonly href?: string;
};

export function remediationFactoryCountMetricPresentation(input: {
  readonly value: number | null | undefined;
  readonly scopeNote: string;
  readonly href?: string;
  readonly signedCount?: boolean;
}): RemediationFactoryMetricPresentation {
  const normalized = parseFiniteNumber(input.value);

  if (normalized === null) {
    return {
      displayValue: REVIEW_SCORECARD_EMPTY_VALUE,
      scopeNote: REVIEW_SCORECARD_NOT_MEASURED_LABEL,
      state: "notMeasured",
    };
  }

  if (!Number.isInteger(normalized)) {
    return {
      displayValue: REVIEW_SCORECARD_EMPTY_VALUE,
      scopeNote: REVIEW_SCORECARD_NOT_MEASURED_LABEL,
      state: "notMeasured",
    };
  }
  if (input.signedCount !== true && normalized < 0) {
    return {
      displayValue: REVIEW_SCORECARD_EMPTY_VALUE,
      scopeNote: REVIEW_SCORECARD_NOT_MEASURED_LABEL,
      state: "notMeasured",
    };
  }

  return {
    displayValue: String(normalized),
    scopeNote: input.scopeNote,
    state: normalized === 0 ? "measuredZero" : "measured",
    href: input.href,
  };
}

export function remediationFactoryDecimalMetricPresentation(input: {
  readonly value: number | null | undefined;
  readonly fractionDigits?: number;
  readonly scopeNote: string;
}): RemediationFactoryMetricPresentation {
  const normalized = parseNonNegativeFiniteNumber(input.value);

  if (normalized === null) {
    return {
      displayValue: REVIEW_SCORECARD_EMPTY_VALUE,
      scopeNote: REVIEW_SCORECARD_NOT_MEASURED_LABEL,
      state: "notMeasured",
    };
  }

  return {
    displayValue: formatRemediationFactoryFixedDecimal(normalized, input.fractionDigits ?? 2),
    scopeNote: input.scopeNote,
    state: normalized === 0 ? "measuredZero" : "measured",
  };
}

export function remediationFactoryPercentMetricPresentation(input: {
  readonly value: number | null | undefined;
  readonly scopeNote: string;
  readonly plainScopeNote?: boolean;
}): RemediationFactoryMetricPresentation {
  const normalized = parseNonNegativeFiniteNumber(input.value);

  if (normalized === null) {
    return {
      displayValue: REVIEW_SCORECARD_EMPTY_VALUE,
      scopeNote: REVIEW_SCORECARD_NOT_MEASURED_LABEL,
      state: "notMeasured",
    };
  }

  const scopeNote =
    input.plainScopeNote === true
      ? input.scopeNote
      : `${WORKSPACE_METRICS_SCOPE}. ${REMEDIATION_FACTORY_PERCENT_POPULATION_LINE} ${input.scopeNote}`;

  return {
    displayValue: formatRemediationFactoryPercentPoints(normalized),
    scopeNote,
    state: normalized === 0 ? "measuredZero" : "measured",
  };
}

export function buildRemediationFactoryExecutiveMetricPresentations(input: {
  readonly metrics: RemediationFactoryMetrics | null | undefined;
  readonly openFindingsHref: string;
  readonly productLine?: ProductLineId;
}): ReadonlyArray<{
  readonly key: string;
  readonly label: string;
  readonly presentation: RemediationFactoryMetricPresentation;
  readonly hint?: string;
}> {
  const metrics = input.metrics;

  const patternExactMatchPresentation = remediationFactoryPercentMetricPresentation({
    value: metrics?.patternCoverageExactMatchPercent,
    scopeNote: REMEDIATION_FACTORY_PATTERN_EXACT_HELPER,
    plainScopeNote: true,
  });

  const criticalExposurePresentation = remediationFactoryCountMetricPresentation({
    value: metrics?.criticalExposureCount,
    scopeNote: `${REMEDIATION_FACTORY_CRITICAL_EXPOSURE_HELPER} ${REMEDIATION_FACTORY_CRITICAL_EXPOSURE_LINK_NOTE}`,
    href: remediationFactoryCriticalExposureHref(input.productLine ?? "architecture"),
  });

  const exceptionsActivePresentation = remediationFactoryCountMetricPresentation({
    value: metrics?.exceptionsActive,
    scopeNote: REMEDIATION_FACTORY_EXCEPTIONS_HELPER,
  });

  const openFindingsPresentation = remediationFactoryCountMetricPresentation({
    value: metrics?.openFindings,
    scopeNote: `${REMEDIATION_FACTORY_OPEN_FINDINGS_HELPER} ${REMEDIATION_FACTORY_OPEN_FINDINGS_LINK_NOTE}`,
    href: input.openFindingsHref,
  });

  return [
    {
      key: "open-findings",
      label: "Open findings",
      presentation: openFindingsPresentation,
    },
    {
      key: "risk-weighted-open",
      label: "Risk-weighted open",
      presentation: remediationFactoryDecimalMetricPresentation({
        value: metrics?.riskWeightedOpen,
        scopeNote: REMEDIATION_FACTORY_RISK_WEIGHTED_HELPER,
      }),
    },
    {
      key: "critical-exposure",
      label: "Critical exposure",
      presentation: criticalExposurePresentation,
      hint:
        criticalExposurePresentation.state === "measuredZero"
          ? `No open findings with ${REMEDIATION_FACTORY_CRITICAL_EXPOSURE_POPULATION} in this metric for the current scope.`
          : undefined,
    },
    {
      key: "recurrence",
      label: "Recurrence",
      presentation: remediationFactoryCountMetricPresentation({
        value: metrics?.recurrenceCount,
        scopeNote: `${WORKSPACE_METRICS_SCOPE}. ${REMEDIATION_FACTORY_RECURRENCE_SCOPE_SENTENCE}`,
      }),
    },
    {
      key: "net-burn",
      label: "Net burn (7d)",
      presentation: remediationFactoryCountMetricPresentation({
        value: metrics?.netBurn,
        scopeNote: REMEDIATION_FACTORY_NET_BURN_HELPER,
        signedCount: true,
      }),
      hint: remediationFactoryNetBurnWeeklyLine(metrics) ?? undefined,
    },
    {
      key: "pattern-exact-match",
      // ExactMatch is the stored match kind. The label uses the same words as the metric tile.
      label: "Pattern exact match %",
      presentation: patternExactMatchPresentation,
      hint:
        patternExactMatchPresentation.state === "notMeasured"
          ? undefined
          : "Pattern keys appear in the priority queue when recorded — not a drill-through from this tile alone.",
    },
    {
      key: "automation",
      label: "Automation %",
      presentation: remediationFactoryPercentMetricPresentation({
        value: metrics?.automationPercent,
        scopeNote: REMEDIATION_FACTORY_AUTOMATION_HELPER,
        plainScopeNote: true,
      }),
    },
    {
      key: "exceptions-active",
      label: "Exceptions active",
      presentation: exceptionsActivePresentation,
      hint: (() => {
        if (metrics == null || exceptionsActivePresentation.state === "notMeasured") {
          return undefined;
        }

        const active = parseNonNegativeFiniteNumber(metrics.exceptionsActive);
        const expiringSoon = parseNonNegativeFiniteNumber(metrics.exceptionsExpiringSoon);

        return remediationFactoryExceptionsExpiringLine(active, expiringSoon) ?? undefined;
      })(),
    },
    {
      key: "average-age",
      label: "Avg age (days)",
      presentation: remediationFactoryDecimalMetricPresentation({
        value: metrics?.averageAgeDays,
        fractionDigits: 1,
        scopeNote: REMEDIATION_FACTORY_AVERAGE_AGE_HELPER,
      }),
    },
  ];
}

export function formatArchitectOutcomeDeltaValue(value: number): string {
  if (value === 0) {
    return "No change";
  }

  return value > 0 ? `+${value}` : String(value);
}

export function architectOutcomeDeltaScopeNote(input: {
  readonly denominator: number | null | undefined;
  readonly populationLabel: string;
}): string {
  const normalizedDenominator = parseNonNegativeFiniteNumber(input.denominator);

  if (normalizedDenominator === null || !Number.isInteger(normalizedDenominator) || normalizedDenominator === 0) {
    return REVIEW_SCORECARD_NOT_MEASURED_LABEL;
  }

  return `${input.populationLabel}: ${normalizedDenominator} resources in comparison scope`;
}

export function architectOutcomeMetricPresentation(input: {
  readonly value: number | null | undefined;
  readonly denominator: number | null | undefined;
  readonly populationLabel: string;
}): RemediationFactoryMetricPresentation {
  const normalized = parseFiniteNumber(input.value);

  if (normalized === null) {
    return {
      displayValue: REVIEW_SCORECARD_EMPTY_VALUE,
      scopeNote: REVIEW_SCORECARD_NOT_MEASURED_LABEL,
      state: "notMeasured",
    };
  }

  return {
    displayValue: formatArchitectOutcomeDeltaValue(normalized),
    scopeNote: architectOutcomeDeltaScopeNote({
      denominator: input.denominator,
      populationLabel: input.populationLabel,
    }),
    state: normalized === 0 ? "measuredZero" : "measured",
  };
}
