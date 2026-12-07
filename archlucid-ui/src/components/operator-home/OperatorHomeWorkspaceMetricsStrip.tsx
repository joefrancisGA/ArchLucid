"use client";

import Link from "next/link";
import { useSearchParams } from "next/navigation";

import { InlineGlossaryChip } from "@/components/InlineGlossaryChip";

import { SelfDescribingMetricCount } from "@/components/usability/SelfDescribingMetricCount";
import type { OperatorHomeRunsDashboardModel } from "@/app/(operator)/_sections/operator-home-runs-dashboard-model";
import { useFinishSetupReadinessContext } from "@/hooks/use-finish-setup-readiness-context";
import {
  formatOperatorHomeCompactMetricsLine,
  formatSetupReadinessLabel,
} from "@/lib/operator/operator-home-workspace-metrics";
import { deriveOperatorHomeTenantCountingSnapshot } from "@/lib/operator/operator-home-tenant-counting";
import {
  OPERATOR_HOME_GOVERNANCE_APPROVAL_WARNING_PLURAL,
  OPERATOR_HOME_GOVERNANCE_APPROVAL_WARNING_SINGULAR,
} from "@/lib/operator/operator-home-governance-approval-warning-copy";
import {
  homeGovernanceWarningsClearHrefFromSearch,
  homeGovernanceWarningsHrefFromSearch,
  homeGovernanceWarningsQueryEnabled,
} from "@/components/operator-home/runs-dashboard-panel-presentation";
import {
  OPERATOR_HOME_SETUP_READINESS_HREF,
} from "@/lib/operator/operator-home-metric-hrefs";
import {
  operatorHomeActiveReviewsPresentation,
  operatorHomeAwaitingApprovalPresentation,
  operatorHomeFinalizedPackagesPresentation,
  operatorHomeGovernanceWarningsPresentation,
  workspaceOpenFindingsPresentation,
} from "@/lib/metric-count-presentation";
import { useOperatorAttentionSummary } from "@/hooks/use-operator-attention-summary";
import { OPERATOR_HOME_SECTION_HEADING, OPERATOR_LINK, OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { cn } from "@/lib/utils";

type OperatorHomeWorkspaceMetricsStripProps = {
  readonly runsDashboard: OperatorHomeRunsDashboardModel;
  readonly workingMode?: boolean;
};

const METRIC_CARD_CLASS = "min-w-0 flex-1";

const OPERATOR_HOME_WORKSPACE_METRICS_SECTION_TITLE = "Workspace summary";

/** Compact KPI strip for populated workspaces. */
export function OperatorHomeWorkspaceMetricsStrip(
  props: OperatorHomeWorkspaceMetricsStripProps,
): React.JSX.Element | null {
  const readiness = useFinishSetupReadinessContext();
  const searchParams = useSearchParams();
  const { summaries } = useOperatorAttentionSummary();
  const awaitingApprovalCount =
    summaries.find((summary) => summary.partition === "awaiting-approval")?.totalCount ?? 0;
  const countingSnapshot = deriveOperatorHomeTenantCountingSnapshot({
    displayItems: props.runsDashboard.items,
    previewItems: props.runsDashboard.items,
    runsDashboardTotalCount: props.runsDashboard.totalCount,
    awaitingApprovalCount,
  });
  const metrics = countingSnapshot.metrics;

  if (!metrics.hasReviews) {
    return null;
  }

  const activeReviews = metrics.reviewPackagesActive;
  const sealedRecords = metrics.reviewPackagesCommitted;
  const findingsCount = metrics.openFindings;
  const warningsCount = metrics.governanceWarnings;
  const warningsLabel =
    warningsCount === 1
      ? OPERATOR_HOME_GOVERNANCE_APPROVAL_WARNING_SINGULAR
      : OPERATOR_HOME_GOVERNANCE_APPROVAL_WARNING_PLURAL;
  const hasPressureMetrics =
    activeReviews > 0 ||
    sealedRecords > 0 ||
    findingsCount > 0 ||
    warningsCount > 0 ||
    awaitingApprovalCount > 0;

  if (!hasPressureMetrics) {
    return null;
  }

  const warningsFilterActive = homeGovernanceWarningsQueryEnabled(searchParams);
  const warningsHref = warningsFilterActive
    ? homeGovernanceWarningsClearHrefFromSearch(searchParams.toString())
    : homeGovernanceWarningsHrefFromSearch(searchParams.toString());
  const warningsPresentation = {
    ...operatorHomeGovernanceWarningsPresentation(warningsCount, warningsLabel),
    href: warningsHref,
  };

  const compactLine = formatOperatorHomeCompactMetricsLine({
    metrics,
    setupReadyCount: readiness.readyCount,
    setupTotalCount: readiness.totalCount,
    setupReadinessLoading: readiness.phase === "loading",
  });

  const metricTiles: React.JSX.Element[] = [];

  if (activeReviews > 0) {
    metricTiles.push(
      <li key="active-reviews" className={METRIC_CARD_CLASS} data-testid="operator-home-metric-active-reviews">
        <SelfDescribingMetricCount
          presentation={operatorHomeActiveReviewsPresentation(activeReviews)}
          testId="operator-home-metric-active-reviews-count"
        />
      </li>,
    );
  }

  if (sealedRecords > 0) {
    metricTiles.push(
      <li key="finalized-packages" className={METRIC_CARD_CLASS} data-testid="operator-home-metric-finalized-packages">
        <SelfDescribingMetricCount
          presentation={operatorHomeFinalizedPackagesPresentation(sealedRecords)}
          testId="operator-home-metric-finalized-packages-count"
        />
      </li>,
    );
  }

  if (findingsCount > 0) {
    metricTiles.push(
      <li key="open-findings" className={METRIC_CARD_CLASS} data-testid="operator-home-metric-open-findings">
        <SelfDescribingMetricCount
          presentation={workspaceOpenFindingsPresentation(findingsCount)}
          testId="operator-home-metric-open-findings-count"
        />
      </li>,
    );
  }

  if (warningsCount > 0) {
    metricTiles.push(
      <li key="governance-warnings" className={METRIC_CARD_CLASS} data-testid="operator-home-governance-warnings-metric">
        <SelfDescribingMetricCount
          presentation={warningsPresentation}
          testId="operator-home-governance-warnings-metric-count"
        />
      </li>,
    );
  }

  if (awaitingApprovalCount > 0) {
    metricTiles.push(
      <li key="awaiting-approval" className={METRIC_CARD_CLASS} data-testid="operator-home-metric-awaiting-approval">
        <SelfDescribingMetricCount
          presentation={operatorHomeAwaitingApprovalPresentation(awaitingApprovalCount)}
          testId="operator-home-metric-awaiting-approval-count"
        />
      </li>,
    );
  }

  return (
    <section
      aria-labelledby="operator-home-workspace-summary-heading"
      data-testid="operator-home-workspace-metrics-strip"
    >
      <div className="mb-3">
        <h2 id="operator-home-workspace-summary-heading" className={OPERATOR_HOME_SECTION_HEADING}>
          {OPERATOR_HOME_WORKSPACE_METRICS_SECTION_TITLE}
        </h2>
      </div>
      <p className="sr-only">{compactLine}</p>
      <div className="space-y-4" data-testid="operator-home-workspace-metrics-stack">
        <ul className="m-0 grid list-none grid-cols-2 gap-3 p-0 lg:grid-cols-5">
          {metricTiles}
        </ul>
      </div>
      {warningsCount > 0 ? (
        <p className={cn("m-0 mt-2 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}>
          <InlineGlossaryChip nounId="governance-approval" pulseOnFirstEncounter>
            {warningsCount === 1
              ? OPERATOR_HOME_GOVERNANCE_APPROVAL_WARNING_SINGULAR
              : OPERATOR_HOME_GOVERNANCE_APPROVAL_WARNING_PLURAL}
          </InlineGlossaryChip>{" "}
          flag reviews that need a human sign-off before finalization.
        </p>
      ) : null}
      {props.workingMode === true ? null : readiness.phase === "loading" ? (
        <p
          className={cn("m-0 mt-3", OPERATOR_TYPOGRAPHY.helper, "text-al-text-secondary")}
          data-testid="operator-home-metric-setup-readiness"
        >
          Setup …
        </p>
      ) : (
        <p className="m-0 mt-3" data-testid="operator-home-metric-setup-readiness">
          <Link
            href={OPERATOR_HOME_SETUP_READINESS_HREF}
            className={cn("font-medium", OPERATOR_LINK.nav)}
            aria-label={`Workspace setup: ${formatSetupReadinessLabel(readiness.readyCount, readiness.totalCount)}`}
          >
            Setup {readiness.readyCount}/{readiness.totalCount}
          </Link>
        </p>
      )}
    </section>
  );
}
