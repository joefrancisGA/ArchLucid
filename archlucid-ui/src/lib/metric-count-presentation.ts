import type { GovernanceFindingQueueRow } from "@/app/(operator)/governance/findings/governance-finding-queue-row";
import { reviewsHubInventoryFilterHref } from "@/app/(operator)/architecture/reviews/_sections/reviews-hub-inventory-filters";
import { OPERATOR_HOME_GOVERNANCE_WARNINGS_HREF } from "@/lib/operator/operator-home-metric-hrefs";
import { buildReviewDetailTabHref } from "@/lib/review-detail-workspace-tabs";
import { resolveGlobalSearchDeskArchitectureId } from "@/lib/global-search-desk-architecture-id";
import { buildReviewWorkspaceTabHref } from "@/lib/unified-review-workspace-tabs";
import {
  matchesGovernanceFindingsRunScope,
  matchesRiskRegisterFilter,
  type RiskRegisterFilter,
} from "@/lib/architecture/architecture-risk-register-page";
import type { ProductLineId } from "@/lib/product-line/product-line-id";
import { findingsPathForProductLine } from "@/lib/product-line/securenow-compliance-routes";
import { resolveWorkingFindingsInstrumentHref } from "@/lib/resolve-working-findings-instrument-href";

/** Canonical home-surface noun for committed review records (P2-14). */
export const OPERATOR_HOME_SEALED_REVIEW_RECORD_NOUN = {
  singular: "sealed review record",
  plural: "sealed review records",
} as const;

export type MetricCountScopeKind =
  | "workspace"
  | "this-review"
  | "findings-tab"
  | "governance-filter"
  | "reviews-inventory";

export type ReviewsInventoryFilterScope = "Active" | "finalized";

export type MetricCountScopeDimension = {
  readonly kind: MetricCountScopeKind;
  readonly filter?: RiskRegisterFilter;
  readonly reviewsFilter?: ReviewsInventoryFilterScope;
};

export type MetricCountPresentation = {
  readonly count: number;
  readonly noun: string;
  readonly dimensions: readonly MetricCountScopeDimension[];
  /** Extra scope fragments appended after dimension-derived scope (SelfDescribingMetricCount, TB-2152). */
  readonly supplementalScopeLabels?: readonly string[];
  readonly href: string;
};

const SCOPE_LABELS: Record<MetricCountScopeKind, string> = {
  workspace: "this workspace",
  "this-review": "this review",
  "findings-tab": "findings tab",
  "governance-filter": "findings queue",
  "reviews-inventory": "reviews list",
};

const REVIEWS_INVENTORY_SCOPE_LABELS: Record<ReviewsInventoryFilterScope, string> = {
  Active: "active",
  finalized: "finalized",
};

const FILTER_SCOPE_LABELS: Partial<Record<RiskRegisterFilter, string>> = {
  open: "open",
  stale: "stale",
  "expiring-soon": "expiring soon",
  "high-severity": "high severity",
  "critical-error": "critical and error",
  "needs-decision": "needs decision",
  "remediated-recent": "remediated (30 days)",
  all: "all rows",
};

function scopePartRedundantWithNoun(scopePart: string, noun: string): boolean {
  const normalizedNoun = noun.trim().toLowerCase();
  const normalizedScope = scopePart.trim().toLowerCase();

  if (normalizedScope.length === 0 || normalizedNoun.length === 0) {
    return false;
  }

  return normalizedNoun.includes(normalizedScope);
}

function resolveMetricCountScopePart(dimension: MetricCountScopeDimension): string {
  if (dimension.kind === "governance-filter" && dimension.filter !== undefined) {
    return FILTER_SCOPE_LABELS[dimension.filter] ?? dimension.filter;
  }

  if (dimension.kind === "reviews-inventory" && dimension.reviewsFilter !== undefined) {
    return REVIEWS_INVENTORY_SCOPE_LABELS[dimension.reviewsFilter] ?? dimension.reviewsFilter;
  }

  return SCOPE_LABELS[dimension.kind];
}

export function formatMetricCountScopeLabel(
  dimensions: readonly MetricCountScopeDimension[],
  options?: { readonly noun?: string },
): string {
  const noun = options?.noun?.trim() ?? "";

  const parts = dimensions
    .map((dimension) => resolveMetricCountScopePart(dimension))
    .filter((scopePart) => noun.length === 0 || !scopePartRedundantWithNoun(scopePart, noun));

  return parts.join(" · ");
}

export function formatMetricCountScopeLabelFromPresentation(presentation: MetricCountPresentation): string {
  const fromDimensions = formatMetricCountScopeLabel(presentation.dimensions, { noun: presentation.noun });
  const supplemental =
    presentation.supplementalScopeLabels?.map((label) => label.trim()).filter((label) => label.length > 0) ?? [];

  if (supplemental.length === 0) {
    return fromDimensions;
  }

  const supplementalJoined = supplemental.join(" · ");

  if (fromDimensions.length === 0) {
    return supplementalJoined;
  }

  return `${fromDimensions} · ${supplementalJoined}`;
}

export function formatMetricCountHeadline(presentation: MetricCountPresentation): string {
  const scope = formatMetricCountScopeLabelFromPresentation(presentation);

  if (scope.length === 0) {
    return `${presentation.count} ${presentation.noun}`;
  }

  return `${presentation.count} ${presentation.noun} · ${scope}`;
}

export function buildGovernanceFindingsQueueHref(input?: {
  readonly runId?: string | null;
  readonly filter?: RiskRegisterFilter;
  readonly basePath?: string;
}): string {
  const params = new URLSearchParams();

  if (input?.runId !== null && input?.runId !== undefined && input.runId.trim().length > 0) {
    params.set("runId", input.runId.trim());
  }

  if (input?.filter !== undefined && input.filter !== "all") {
    params.set("filter", input.filter);
  }

  const query = params.toString();

  const basePath = input?.basePath?.trim() || "/governance/findings";

  return query.length > 0 ? `${basePath}?${query}` : basePath;
}

export function buildReviewDetailFindingsTabHref(runId: string): string {
  const trimmedRunId = runId.trim();
  const architectureId = resolveGlobalSearchDeskArchitectureId({ runId: trimmedRunId });

  return buildReviewDetailTabHref(trimmedRunId, "findings", {
    architectureId,
  });
}

export function buildArchitectureClarificationsTabHref(runId: string): string {
  return buildReviewWorkspaceTabHref(runId.trim(), "decisions-remediation");
}

export function architectureOpenClarificationsPresentation(
  runId: string,
  count: number,
): MetricCountPresentation {
  return {
    count,
    noun: count === 1 ? "open clarification" : "open clarifications",
    dimensions: [{ kind: "this-review" }],
    href: buildArchitectureClarificationsTabHref(runId),
  };
}

export function reviewFindingsCountPresentation(runId: string, count: number): MetricCountPresentation {
  return {
    count,
    noun: count === 1 ? "finding" : "findings",
    dimensions: [{ kind: "this-review" }, { kind: "findings-tab" }],
    href: buildReviewDetailFindingsTabHref(runId),
  };
}

export function architectureAssessmentFindingsPresentation(
  runId: string,
  count: number,
): MetricCountPresentation {
  return {
    count,
    noun: count === 1 ? "assessment finding" : "assessment findings",
    dimensions: [{ kind: "this-review" }, { kind: "findings-tab" }],
    href: buildReviewWorkspaceTabHref(runId, "findings"),
  };
}

export function reviewFindingsGovernanceQueuePresentation(
  runId: string,
  count: number,
  workingInstrument?: {
    readonly architectureId: string;
    readonly isWorkingMode: boolean;
  },
  productLine: ProductLineId = "architecture",
): MetricCountPresentation {
  const trimmedRunId = runId.trim();

  return {
    count,
    noun: count === 1 ? "finding" : "findings",
    dimensions: [{ kind: "this-review" }, { kind: "governance-filter", filter: "all" }],
    href: resolveWorkingFindingsInstrumentHref({
      architectureId: workingInstrument?.architectureId ?? null,
      runId: trimmedRunId,
      filter: "all",
      isWorkingMode: workingInstrument?.isWorkingMode === true,
      productLine,
    }),
  };
}

export function workspaceOpenFindingsPresentation(
  count: number,
  productLine: ProductLineId = "architecture",
): MetricCountPresentation {
  return {
    count,
    noun: count === 1 ? "open finding" : "open findings",
    dimensions: [{ kind: "governance-filter", filter: "open" }],
    supplementalScopeLabels: ["this workspace", "open"],
    href: buildGovernanceFindingsQueueHref({
      filter: "open",
      basePath: findingsPathForProductLine(productLine),
    }),
  };
}

export function operatorHomeActiveReviewsPresentation(count: number): MetricCountPresentation {
  return {
    count,
    noun: count === 1 ? "active review" : "active reviews",
    dimensions: [{ kind: "reviews-inventory", reviewsFilter: "Active" }],
    href: reviewsHubInventoryFilterHref("Active"),
  };
}

export function operatorHomeFinalizedPackagesPresentation(count: number): MetricCountPresentation {
  const noun =
    count === 1
      ? OPERATOR_HOME_SEALED_REVIEW_RECORD_NOUN.singular
      : OPERATOR_HOME_SEALED_REVIEW_RECORD_NOUN.plural;

  return {
    count,
    noun,
    dimensions: [{ kind: "reviews-inventory", reviewsFilter: "finalized" }],
    href: reviewsHubInventoryFilterHref("finalized"),
  };
}

export function operatorHomeGovernanceWarningsPresentation(
  count: number,
  noun: string,
): MetricCountPresentation {
  return {
    count,
    noun,
    dimensions: [],
    href: OPERATOR_HOME_GOVERNANCE_WARNINGS_HREF,
  };
}

export function operatorHomeAwaitingApprovalPresentation(count: number): MetricCountPresentation {
  return {
    count,
    noun: count === 1 ? "review awaiting approval" : "reviews awaiting approval",
    dimensions: [],
    href: "/?tab=awaiting-approval",
  };
}

export function governanceRegisterMetricNoun(filter: RiskRegisterFilter, count: number, noun: string): string {
  if (filter !== "no-owner") {
    return noun;
  }

  return count === 1 ? "finding without an owner" : "findings without an owner";
}

export function governanceRegisterMetricPresentation(input: {
  readonly count: number;
  readonly noun: string;
  readonly filter: RiskRegisterFilter;
  readonly runId?: string | null;
  readonly productLine?: ProductLineId;
}): MetricCountPresentation {
  const scopedRunId = input.runId?.trim() ?? "";
  const productLine = input.productLine ?? "architecture";

  return {
    count: input.count,
    noun: governanceRegisterMetricNoun(input.filter, input.count, input.noun),
    dimensions:
      scopedRunId.length > 0
        ? [{ kind: "this-review" }, { kind: "governance-filter", filter: input.filter }]
        : [{ kind: "workspace" }, { kind: "governance-filter", filter: input.filter }],
    href: buildGovernanceFindingsQueueHref({
      runId: scopedRunId.length > 0 ? scopedRunId : null,
      filter: input.filter,
      basePath: findingsPathForProductLine(productLine),
    }),
  };
}

export function countGovernanceFindingRowsForReview(
  rows: readonly GovernanceFindingQueueRow[],
  runId: string,
): number {
  return rows.filter(
    (row) => row.recordKind === "finding" && matchesGovernanceFindingsRunScope(row, runId),
  ).length;
}

export function countGovernanceRowsMatchingFilter(
  rows: readonly GovernanceFindingQueueRow[],
  filter: RiskRegisterFilter,
  runId?: string | null,
): number {
  return rows.filter(
    (row) =>
      matchesGovernanceFindingsRunScope(row, runId) && matchesRiskRegisterFilter(row, filter),
  ).length;
}

/** Golden-path parity: review explanation finding count vs governance finding rows for the same review. */
export function assertReviewFindingsGovernanceParity(input: {
  readonly reviewFindingCount: number;
  readonly rows: readonly GovernanceFindingQueueRow[];
  readonly runId: string;
}): { readonly matches: boolean; readonly governanceFindingCount: number } {
  const governanceFindingCount = countGovernanceFindingRowsForReview(input.rows, input.runId);

  return {
    matches: governanceFindingCount === input.reviewFindingCount,
    governanceFindingCount,
  };
}
