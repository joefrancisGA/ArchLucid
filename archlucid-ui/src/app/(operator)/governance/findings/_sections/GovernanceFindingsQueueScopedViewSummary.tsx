"use client";

import Link from "next/link";

import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { GOVERNANCE_FINDINGS_CRITICAL_IN_VIEW_LABEL } from "@/lib/governance/governance-findings-queue-scoped-view-copy";
import { governanceRegisterMetricPresentation } from "@/lib/metric-count-presentation";
import type { ProductLineId } from "@/lib/product-line/product-line-id";
import { cn } from "@/lib/utils";

export type GovernanceFindingsQueueScopedViewSummaryProps = {
  readonly criticalFindings: number;
  readonly scopedRunId: string | null;
  readonly productLine: ProductLineId;
};

/** Counts derived from scopedRows only — not workspace posture or hidden totals. */
export function GovernanceFindingsQueueScopedViewSummary(
  props: GovernanceFindingsQueueScopedViewSummaryProps,
): React.JSX.Element {
  const presentation = governanceRegisterMetricPresentation({
    count: props.criticalFindings,
    noun: props.criticalFindings === 1 ? "critical finding" : "critical findings",
    filter: "critical-error",
    runId: props.scopedRunId,
    productLine: props.productLine,
  });

  return (
    <p
      className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
      data-testid="governance-findings-scoped-view-summary"
    >
      <span data-testid="governance-findings-scoped-critical-count-label">
        {GOVERNANCE_FINDINGS_CRITICAL_IN_VIEW_LABEL}
      </span>
      {" · "}
      <Link
        href={presentation.href}
        className={cn(
          "font-medium tabular-nums text-al-link",
          props.criticalFindings === 0 ? "text-al-text-secondary" : "text-al-text-primary",
        )}
        data-testid="governance-findings-scoped-critical-count-value"
      >
        {props.criticalFindings}
      </Link>
    </p>
  );
}