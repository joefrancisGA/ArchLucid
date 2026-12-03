import {
  ARCHITECTURE_RISK_REGISTER_PAGE_SUBTITLE,
  ARCHITECTURE_RISK_REGISTER_PAGE_TITLE,
  computeArchitectureRiskRegisterSummary,
  matchesGovernanceFindingsRunScope,
  matchesRiskRegisterFilter,
  type RiskRegisterFilter,
} from "@/lib/architecture/architecture-risk-register-page";
import {
  GOVERNANCE_FINDINGS_PAGE_SUBTITLE_BUYER,
} from "@/lib/governance-findings-page-copy";
import {
  BUYER_GOVERNANCE_FINDINGS_PAGE_TITLE,
} from "@/lib/buyer/buyer-polish-copy";
import type { ProductLineId } from "@/lib/product-line/product-line-id";
import { isSecureNowProductLine } from "@/lib/product-line/securenow-cloud-platform-policy";
import {
  resolveSecureNowGovernanceFindingsClaimDiscipline,
  resolveSecureNowGovernanceFindingsPageSubtitle,
  resolveSecureNowGovernanceFindingsPageTitle,
} from "@/lib/product-line/securenow-governance-findings-copy";
import {
  resolveGovernanceAssignedToMeClaimDiscipline,
  resolveGovernanceAssignedToMePageSubtitle,
} from "@/lib/product-line/securenow-governance-assigned-to-me-copy";
import {
  comparePageHrefWithLifecycleAnchor,
  COMPARE_FINDING_LIFECYCLE_ANCHOR,
} from "@/lib/compare-finding-lifecycle";
import { comparePageHrefAdaptive } from "@/lib/compare-url-query-params";
import {
  GOVERNANCE_ASSIGNED_TO_ME_FINDINGS_FILTER_NO_MATCH_COMPACT,
  GOVERNANCE_ASSIGNED_TO_ME_FINDINGS_LOAD_FAILED_COMPACT,
  GOVERNANCE_FINDINGS_FILTER_NO_MATCH_COMPACT,
  GOVERNANCE_FINDINGS_LOAD_FAILED_COMPACT,
} from "@/lib/enterprise-compact-empty-state-presets";
import { GOVERNANCE_FINDINGS_CLAIM_DISCIPLINE } from "@/lib/governance/governance-findings-evidence-copy";
import {
  resolveInhabitedFindingsDocumentPresentation,
  type InhabitedFindingsDocumentInput,
} from "@/lib/inhabit/inhabit-findings-document-presentation";
import {
  resolveSystemNotJobGovernanceFindingsClaimDiscipline,
  resolveSystemNotJobGovernanceFindingsPageSubtitle,
} from "@/lib/system-not-job-findings-are-verbs-on-the-system";
import { SECURENOW_ASSIGNED_TO_ME_FINDINGS_PATH } from "@/lib/governance/governance-route-paths";
import { assignedToMeFindingsPathForProductLine } from "@/lib/product-line/securenow-assigned-to-me-route";
import { findingsPathForProductLine } from "@/lib/product-line/securenow-compliance-routes";
import { resolveSecureNowPageHeading } from "@/lib/product-line/securenow-page-heading";
import {
  type GovernanceFindingInspectHrefOptions,
  resolveGovernanceQueueAuxiliaryFindingHref,
} from "@/components/governance/findings/governance-findings-navigation";
import { resolveContinueLastGovernanceFinding } from "@/lib/resolve-continue-last-governance-finding";
import {
  governanceFindingsQueueActiveFilterChips,
  governanceFindingsQueueActiveFiltersSummary,
} from "@/lib/governance/governance-findings-queue-active-filters";
import { resolveGovernanceAssignedToMeOldestFinding } from "@/lib/governance/resolve-governance-assigned-to-me-oldest-finding";
import { normalizeGovernanceQueueFindingId, governanceQueueRowFindingIdEquals } from "@/lib/governance/governance-findings-queue-selection";
import { buildSponsorStoryDispositionCountsFromRows } from "@/lib/sponsor-story-synopsis";
import {
  EMPTY_FINDINGS_NATURAL_LANGUAGE_FACETS,
  matchesFindingsNaturalLanguageFacets,
  type FindingsNaturalLanguageFacets,
} from "@/lib/findings/findings-natural-language-filter";
import {
  filterGovernanceRowsForJobView,
  type FindingJobView,
} from "@/lib/findings/finding-job-view";
import { matchesGovernanceFindingsSearchQuery } from "@/lib/governance/governance-findings-queue-search";
import { matchesGovernanceFindingsArchitectureScope } from "@/lib/governance/governance-findings-architecture-scope";

import type { ArchitectureDraftRegistryEntry } from "@/lib/architecture/architecture-draft-registry";
import { parseNestedReviewDeskFromPathname } from "@/lib/architecture/review-url-state-pathname";
import { resolveWorkingRunReviewLocator } from "@/lib/architecture/resolve-working-run-review-locator";
import { resolveGlobalSearchDeskArchitectureId } from "@/lib/global-search-desk-architecture-id";
import { buildReviewDetailTabHref } from "@/lib/review-detail-workspace-tabs";

import type { GovernanceFindingQueueRow } from "./governance-finding-queue-row";

export function formatGovernanceFindingsQueueCountBreakdown(
  displayedRows: readonly GovernanceFindingQueueRow[],
  scopedRows: readonly GovernanceFindingQueueRow[],
  filtered: boolean,
): string {
  const countByKind = (
    rows: readonly GovernanceFindingQueueRow[],
  ): { findings: number; decisions: number } => {
    let findings = 0;
    let decisions = 0;

    for (const row of rows) {
      if (row.recordKind === "finding") {
        findings += 1;
      } else if (row.recordKind === "decision") {
        decisions += 1;
      }
    }

    return { findings, decisions };
  };

  const suffix = filtered ? " · filtered view" : "";

  const displayedCounts = countByKind(displayedRows);
  const scopedCounts = countByKind(scopedRows);

  const displayedFindings = displayedCounts.findings;
  const displayedDecisions = displayedCounts.decisions;
  const scopedFindings = scopedCounts.findings;
  const scopedDecisions = scopedCounts.decisions;

  return `${displayedFindings} finding${displayedFindings === 1 ? "" : "s"} · ${displayedDecisions} decision${displayedDecisions === 1 ? "" : "s"} shown of ${scopedFindings} finding${scopedFindings === 1 ? "" : "s"} + ${scopedDecisions} decision${scopedDecisions === 1 ? "" : "s"}${suffix}`;
}

export function filterGovernanceFindingsArchitectureScopedRows(
  rows: readonly GovernanceFindingQueueRow[],
  scopedRunIds: ReadonlySet<string> | null,
): GovernanceFindingQueueRow[] {
  return rows.filter((row) => matchesGovernanceFindingsArchitectureScope(row, scopedRunIds));
}

export function filterGovernanceFindingsScopedRows(
  rows: readonly GovernanceFindingQueueRow[],
  scopedRunId: string | null,
): GovernanceFindingQueueRow[] {
  return rows.filter((row) => matchesGovernanceFindingsRunScope(row, scopedRunId));
}

export function filterGovernanceFindingsDisplayedRows(
  scopedRows: readonly GovernanceFindingQueueRow[],
  registerFilter: RiskRegisterFilter,
  nlFacets: FindingsNaturalLanguageFacets,
  effectiveJobView: FindingJobView | null,
  searchQuery: string = "",
): GovernanceFindingQueueRow[] {
  const facetFilteredRows = scopedRows.filter(
    (row) =>
      matchesRiskRegisterFilter(row, registerFilter) &&
      matchesFindingsNaturalLanguageFacets(
        {
          title: row.title,
          severity: row.severity,
          status: row.status,
          latestDisposition: row.latestDisposition,
        },
        nlFacets,
      ) &&
      matchesGovernanceFindingsSearchQuery(row, searchQuery),
  );

  if (effectiveJobView === null) {
    return facetFilteredRows;
  }

  return filterGovernanceRowsForJobView(facetFilteredRows, effectiveJobView);
}

export function computeGovernanceFindingsRegisterSummary(
  scopedRows: readonly GovernanceFindingQueueRow[],
) {
  return computeArchitectureRiskRegisterSummary(scopedRows);
}

export function extractGovernanceFindingIds(
  displayedRows: readonly GovernanceFindingQueueRow[],
): string[] {
  return displayedRows
    .filter((row) => row.recordKind === "finding")
    .map((row) => normalizeGovernanceQueueFindingId(row.findingId))
    .filter((id) => id.length > 0);
}

export function resolveGovernanceFindingRunIdFromDisplayedRows(
  displayedRows: readonly GovernanceFindingQueueRow[],
  findingId: string,
): string | null {
  const match = displayedRows.find(
    (row) =>
      row.recordKind === "finding"
      && governanceQueueRowFindingIdEquals(row.findingId, findingId),
  );

  return match?.runId ?? null;
}

export type FirstFindingTriageTarget = {
  readonly findingId: string;
  readonly findingTitle: string;
  readonly href: string;
};

export function resolveFirstFindingTriageTarget(
  displayedRows: readonly GovernanceFindingQueueRow[],
  isAssignedToMe: boolean,
  findingsQueueRunId?: string | null,
  inspectHrefOptions?: GovernanceFindingInspectHrefOptions,
): FirstFindingTriageTarget | null {
  if (isAssignedToMe) {
    return null;
  }

  const row = displayedRows.find((candidate) => candidate.recordKind === "finding");

  if (row === undefined) {
    return null;
  }

  return {
    findingId: row.findingId,
    findingTitle: row.title,
    href: resolveGovernanceQueueAuxiliaryFindingHref(row.runId, row.findingId, {
      inspectHrefOptions,
      findingsQueueRunId,
    }),
  };
}

export function resolveContinueLastFindingTarget(
  displayedRows: readonly GovernanceFindingQueueRow[],
  findingsQueueRunId?: string | null,
  inspectHrefOptions?: GovernanceFindingInspectHrefOptions,
  options?: { readonly allowRecentWithoutLoadedRow?: boolean },
) {
  return resolveContinueLastGovernanceFinding(
    displayedRows,
    findingsQueueRunId,
    inspectHrefOptions,
    options,
  );
}

export type AssignedToMeOldestFindingTarget = {
  readonly target: NonNullable<ReturnType<typeof resolveGovernanceAssignedToMeOldestFinding>>;
  readonly href: string;
};

export function resolveAssignedToMeOldestFindingTarget(
  rows: readonly GovernanceFindingQueueRow[],
  isAssignedToMe: boolean,
  inspectHrefOptions?: GovernanceFindingInspectHrefOptions,
): AssignedToMeOldestFindingTarget | null {
  if (!isAssignedToMe) {
    return null;
  }

  const target = resolveGovernanceAssignedToMeOldestFinding(rows);

  if (target === null) {
    return null;
  }

  return {
    target,
    href: resolveGovernanceQueueAuxiliaryFindingHref(target.runId, target.findingId, {
      inspectHrefOptions,
      usePeerInspectRoute: true,
    }),
  };
}

export function deriveSponsorSynopsisPackageTitle(
  displayedRows: readonly GovernanceFindingQueueRow[],
  scopedRunId: string | null,
): string {
  const firstFinding = displayedRows.find((row) => row.recordKind === "finding");
  const hasExplicitReview = scopedRunId !== null && scopedRunId.length > 0;
  if (
    !hasExplicitReview &&
    displayedRows.some((row) => row.recordKind === "finding" && row.runId !== firstFinding?.runId)
  ) {
    return "this workspace";
  }

  return firstFinding?.runLabel ?? (hasExplicitReview ? scopedRunId : "this workspace");
}

export function deriveSponsorSynopsisCounts(
  displayedRows: readonly GovernanceFindingQueueRow[],
) {
  return buildSponsorStoryDispositionCountsFromRows(
    displayedRows.filter((row) => row.recordKind === "finding"),
  );
}

export function deriveGovernanceFindingsActiveFiltersSummary(
  registerFilter: RiskRegisterFilter,
  jobView: FindingJobView,
  nlFacets: FindingsNaturalLanguageFacets,
  jobViewFilterActive: boolean,
  searchQuery: string = "",
): string | null {
  return governanceFindingsQueueActiveFiltersSummary(
    governanceFindingsQueueActiveFilterChips({
      registerFilter,
      jobView,
      nlFacets,
      jobViewFilterActive,
      searchQuery,
    }),
  );
}

export function countAssignedToMeLoadedFindings(
  rows: readonly GovernanceFindingQueueRow[],
): number {
  return rows.filter((row) => row.recordKind === "finding").length;
}

/** Count query data is null when the API payload is not a finite number. */
export function assignedToMeCountDataOrUndefined(
  value: number | null | undefined,
): number | undefined {
  return typeof value === "number" && Number.isFinite(value) ? value : undefined;
}

export function hasAssignedToMeCountMismatch(options: {
  readonly isAssignedToMe: boolean;
  readonly loading: boolean;
  readonly loadFailed: boolean;
  readonly assignedToMeCountData: number | undefined;
  readonly assignedToMeLoadedFindingCount: number;
}): boolean {
  return (
    options.isAssignedToMe &&
    !options.loading &&
    !options.loadFailed &&
    options.assignedToMeCountData !== undefined &&
    options.assignedToMeCountData !== options.assignedToMeLoadedFindingCount
  );
}

export { EMPTY_FINDINGS_NATURAL_LANGUAGE_FACETS };

export type ResolveGovernanceFindingsPresentationOptions = {
  readonly workingMode?: boolean;
  readonly pathname?: string | null;
  readonly scopedArchitectureId?: string | null;
  readonly architectureDisplayName?: string | null;
  readonly scopedRunId?: string | null;
  readonly scopedRunTitle?: string | null;
  readonly productLineId?: ProductLineId;
};

function resolveInhabitedPresentationInput(
  options: ResolveGovernanceFindingsPresentationOptions,
): InhabitedFindingsDocumentInput {
  return {
    workingMode: options.workingMode === true,
    pathname: options.pathname ?? null,
    scopedArchitectureId: options.scopedArchitectureId ?? null,
    architectureDisplayName: options.architectureDisplayName ?? null,
    scopedRunId: options.scopedRunId ?? null,
    scopedRunTitle: options.scopedRunTitle ?? null,
    productLineId: options.productLineId,
  };
}

export function resolveGovernanceFindingsPageTitle(
  isAssignedToMe: boolean,
  buyerPolishedShell: boolean,
  options: ResolveGovernanceFindingsPresentationOptions = {},
): string {
  if (isAssignedToMe) {
    return resolveSecureNowPageHeading(
      options.productLineId ?? "architecture",
      "Assigned to me",
      SECURENOW_ASSIGNED_TO_ME_FINDINGS_PATH,
    );
  }

  if (isSecureNowProductLine(options.productLineId ?? "architecture")) {
    return resolveSecureNowGovernanceFindingsPageTitle();
  }

  const inhabited = resolveInhabitedFindingsDocumentPresentation(resolveInhabitedPresentationInput(options));

  if (inhabited !== null) {
    return inhabited.pageTitle;
  }

  return buyerPolishedShell ? BUYER_GOVERNANCE_FINDINGS_PAGE_TITLE : ARCHITECTURE_RISK_REGISTER_PAGE_TITLE;
}

export function resolveGovernanceFindingsPageSubtitle(
  isAssignedToMe: boolean,
  buyerPolishedShell: boolean,
  productLineId: ProductLineId = "architecture",
  options: ResolveGovernanceFindingsPresentationOptions = {},
): string {
  if (isAssignedToMe) {
    return resolveGovernanceAssignedToMePageSubtitle(productLineId, buyerPolishedShell);
  }

  const presentationOptions = { ...options, productLineId };

  if (isSecureNowProductLine(productLineId)) {
    return resolveSecureNowGovernanceFindingsPageSubtitle();
  }

  const inhabited = resolveInhabitedFindingsDocumentPresentation(
    resolveInhabitedPresentationInput(presentationOptions),
  );

  if (inhabited !== null) {
    return inhabited.pageSubtitle;
  }

  const guidedSubtitle = buyerPolishedShell
    ? GOVERNANCE_FINDINGS_PAGE_SUBTITLE_BUYER
    : ARCHITECTURE_RISK_REGISTER_PAGE_SUBTITLE;

  return resolveSystemNotJobGovernanceFindingsPageSubtitle({
    workingMode: options.workingMode === true,
    pathname: options.pathname ?? null,
    guidedCopy: guidedSubtitle,
  });
}

export function resolveGovernanceFindingsClaimDiscipline(
  isAssignedToMe: boolean,
  productLineId: ProductLineId,
  buyerPolishedShell: boolean,
  options: ResolveGovernanceFindingsPresentationOptions = {},
): string {
  if (isAssignedToMe) {
    return resolveGovernanceAssignedToMeClaimDiscipline(productLineId, buyerPolishedShell);
  }

  const presentationOptions = { ...options, productLineId };

  if (isSecureNowProductLine(productLineId)) {
    return resolveSecureNowGovernanceFindingsClaimDiscipline();
  }

  const inhabited = resolveInhabitedFindingsDocumentPresentation(
    resolveInhabitedPresentationInput(presentationOptions),
  );

  if (inhabited !== null) {
    return inhabited.claimDiscipline;
  }

  return resolveSystemNotJobGovernanceFindingsClaimDiscipline({
    workingMode: options.workingMode === true,
    pathname: options.pathname ?? null,
    guidedCopy: GOVERNANCE_FINDINGS_CLAIM_DISCIPLINE,
  });
}

export function resolveGovernanceFindingsNavHref(
  isAssignedToMe: boolean,
  productLineId: ProductLineId = "architecture",
): string {
  if (isAssignedToMe) {
    return assignedToMeFindingsPathForProductLine(productLineId);
  }

  return findingsPathForProductLine(productLineId);
}

export function resolveGovernanceFindingsLoadFailedPreset(isAssignedToMe: boolean) {
  return isAssignedToMe
    ? GOVERNANCE_ASSIGNED_TO_ME_FINDINGS_LOAD_FAILED_COMPACT
    : GOVERNANCE_FINDINGS_LOAD_FAILED_COMPACT;
}

export function resolveGovernanceFindingsFilterNoMatchPreset(isAssignedToMe: boolean) {
  return isAssignedToMe
    ? GOVERNANCE_ASSIGNED_TO_ME_FINDINGS_FILTER_NO_MATCH_COMPACT
    : GOVERNANCE_FINDINGS_FILTER_NO_MATCH_COMPACT;
}

export function resolveScopedFindingLifecycleCompareHref(
  scopedRunId: string | null,
  priorCommittedRunId: string | null | undefined,
): string | null {
  if (scopedRunId === null || scopedRunId.length === 0) {
    return null;
  }

  const laterOnlyHref = `${comparePageHrefAdaptive("", scopedRunId)}#${COMPARE_FINDING_LIFECYCLE_ANCHOR}`;
  const priorRunId = priorCommittedRunId?.trim() ?? "";

  if (priorRunId.length === 0) {
    return laterOnlyHref;
  }

  return comparePageHrefWithLifecycleAnchor(priorRunId, scopedRunId);
}

export type ResolveGovernanceFindingsSponsorHandoffHrefInput = {
  readonly pathname?: string | null;
  readonly scopedArchitectureId?: string | null;
  readonly draftRegistryEntries?: readonly ArchitectureDraftRegistryEntry[];
};

export function resolveGovernanceFindingsSponsorHandoffHref(
  scopedRunId: string | null,
  input?: ResolveGovernanceFindingsSponsorHandoffHrefInput,
): string | null {
  if (scopedRunId === null || scopedRunId.length === 0) {
    return null;
  }

  const runId = scopedRunId.trim();
  let architectureId = input?.scopedArchitectureId?.trim() ?? "";
  const path = input?.pathname?.trim() ?? "";

  if (architectureId.length === 0 && path.length > 0) {
    const nestedDesk = parseNestedReviewDeskFromPathname(path);

    if (nestedDesk !== null && nestedDesk.reviewRunId === runId) {
      architectureId = nestedDesk.architectureId;
    }
  }

  if (architectureId.length === 0) {
    const locator = resolveWorkingRunReviewLocator({
      runId,
      draftRegistryEntries: input?.draftRegistryEntries,
    });

    if (locator.architectureId !== null) {
      architectureId = locator.architectureId;
    }
  }

  if (architectureId.length === 0) {
    const continuityArchitectureId = resolveGlobalSearchDeskArchitectureId({
      runId,
      pathname: path,
    });

    if (continuityArchitectureId !== null) {
      architectureId = continuityArchitectureId;
    }
  }

  return buildReviewDetailTabHref(runId, "review-package", {
    architectureId: architectureId.length > 0 ? architectureId : null,
  });
}
