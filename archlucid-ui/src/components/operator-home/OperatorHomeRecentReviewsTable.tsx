"use client";

import Link from "next/link";
import { useRouter } from "next/navigation";

import {
  resolveRunHomeStatusTag,
  runListPrimaryTitle,
} from "@/components/operator-home/runs-dashboard-helpers";
import { ReviewClarificationOutcome } from "@/components/runs/ReviewClarificationOutcome";
import {
  EnterpriseTable,
  EnterpriseTableBody,
  EnterpriseTableCell,
  EnterpriseTableHead,
  EnterpriseTableHeadRow,
  EnterpriseTableHeaderCell,
  EnterpriseTableInteractiveRow,
} from "@/components/ui/enterprise-table";
import { StatusTag } from "@/components/ui/status-tag";
import { DemoDataBadge } from "@/components/usability/DemoDataBadge";
import {
  OPERATOR_HOME_YOUR_WORK_COLUMN_CREATED,
  OPERATOR_HOME_YOUR_WORK_COLUMN_NAME,
  OPERATOR_HOME_YOUR_WORK_COLUMN_STATUS,
  OPERATOR_HOME_YOUR_WORK_COLUMN_UPDATED,
} from "@/lib/buyer/buyer-polish-copy";
import { isShowcaseSampleOfAnyKind } from "@/lib/demo-run-canonical";
import { isDemoSeededOverviewInjectedRun } from "@/lib/demo-seeded-overview";
import { OPERATOR_LINK, OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import {
  formatRunHomeListUpdatedLabel,
  runHomeListUsesCreatedTimestampFallback,
} from "@/lib/operator/operator-home-run-list-insight";
import { cn } from "@/lib/utils";
import type { ArchitectureDraftRegistryEntry } from "@/lib/architecture/architecture-draft-registry";
import { formatOperatorHomeRecentReviewsShownHereCaption } from "@/lib/operator/operator-home-recent-reviews-outcome";
import { resolveOperatorHomeReviewHref } from "@/lib/operator/resolve-operator-home-review-href";
import { shouldIgnoreRunsListRowActivation } from "@/app/(operator)/architecture/reviews/runs-list-row-activation";
import type { RunSummary } from "@/types/authority";

export type OperatorHomeRecentReviewsTableProps = {
  readonly runs: readonly RunSummary[];
  /** Total tenant rows in the preview pool when more than `runs.length` are available. */
  readonly remainingReviewCount?: number;
  readonly onShowAllReviews?: () => void;
  /** Server-backed draft registry — resolves Working nested review desks when parent architecture is known. */
  readonly draftRegistryEntries?: readonly ArchitectureDraftRegistryEntry[];
};

function isExampleReviewRow(run: RunSummary): boolean {
  const runId = run.runId ?? "";

  return isShowcaseSampleOfAnyKind(runId) || isDemoSeededOverviewInjectedRun(run);
}

/** Home recent-reviews preview table — the row opens the review. */
export function OperatorHomeRecentReviewsTable(
  props: OperatorHomeRecentReviewsTableProps,
): React.JSX.Element | null {
  const router = useRouter();
  const draftRegistryEntries = props.draftRegistryEntries;

  if (props.runs.length === 0) {
    return null;
  }

  const timestampColumnLabel = runHomeListUsesCreatedTimestampFallback(props.runs)
    ? OPERATOR_HOME_YOUR_WORK_COLUMN_CREATED
    : OPERATOR_HOME_YOUR_WORK_COLUMN_UPDATED;
  const shownHereCaption =
    props.remainingReviewCount !== undefined && props.remainingReviewCount > 0
      ? formatOperatorHomeRecentReviewsShownHereCaption(
          props.runs.length,
          props.runs.length + props.remainingReviewCount,
        )
      : null;

  return (
    <div className="space-y-2" data-testid="operator-home-recent-reviews-table-wrapper">
      <EnterpriseTable ariaLabel="Recent reviews" data-testid="operator-home-recent-reviews-table">
        <colgroup>
          <col className="w-[58%]" />
          <col className="w-[22%]" />
          <col className="w-[20%]" />
        </colgroup>
        <EnterpriseTableHead>
          <EnterpriseTableHeadRow>
            <EnterpriseTableHeaderCell>{OPERATOR_HOME_YOUR_WORK_COLUMN_NAME}</EnterpriseTableHeaderCell>
            <EnterpriseTableHeaderCell>{timestampColumnLabel}</EnterpriseTableHeaderCell>
            <EnterpriseTableHeaderCell>{OPERATOR_HOME_YOUR_WORK_COLUMN_STATUS}</EnterpriseTableHeaderCell>
          </EnterpriseTableHeadRow>
        </EnterpriseTableHead>
        <EnterpriseTableBody>
          {props.runs.map((run) => {
            const runId = run.runId ?? "";
            const href = resolveOperatorHomeReviewHref(run, draftRegistryEntries);
            const title = runListPrimaryTitle(run);
            const statusTag = resolveRunHomeStatusTag(run);
            const updatedPresentation = formatRunHomeListUpdatedLabel(run, "home-recent-reviews");
            const isExampleReview = isExampleReviewRow(run);

            return (
              <EnterpriseTableInteractiveRow
                key={runId}
                data-testid={`operator-home-recent-review-row-${runId}`}
                aria-label={title}
                onClick={(event) => {
                  if (shouldIgnoreRunsListRowActivation(event.target)) {
                    event.preventDefault();
                  }
                }}
                onActivate={() => {
                  router.push(href);
                }}
              >
                <EnterpriseTableCell>
                  <div className="flex min-w-0 items-start gap-2">
                    {isExampleReview ? <DemoDataBadge className="shrink-0" /> : null}
                    <div className="min-w-0 flex-1">
                      <span className={cn("block min-w-0 font-medium leading-snug line-clamp-2", OPERATOR_TYPOGRAPHY.body)}>
                        {title}
                      </span>
                      <ReviewClarificationOutcome run={run} />
                    </div>
                  </div>
                </EnterpriseTableCell>
                <EnterpriseTableCell className={cn("text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}>
                  {updatedPresentation !== null ? (
                    <span className="flex min-w-0 flex-col gap-0.5">
                      <time dateTime={updatedPresentation.isoUtc} className="text-al-text-primary">
                        {updatedPresentation.absoluteLabel}
                      </time>
                      <span className="text-al-text-secondary">{updatedPresentation.relativeLabel}</span>
                    </span>
                  ) : (
                    "Updated time was not stored."
                  )}
                </EnterpriseTableCell>
                <EnterpriseTableCell>
                  <StatusTag kind={statusTag.kind} label={statusTag.label} />
                </EnterpriseTableCell>
              </EnterpriseTableInteractiveRow>
            );
          })}
        </EnterpriseTableBody>
      </EnterpriseTable>
      {shownHereCaption !== null ? (
        <p
          className={cn("m-0", OPERATOR_TYPOGRAPHY.helper, "text-al-text-secondary")}
          data-testid="operator-home-recent-reviews-shown-here"
        >
          {shownHereCaption}
        </p>
      ) : null}
      {props.remainingReviewCount !== undefined && props.remainingReviewCount > 0 ? (
        <p className={cn("m-0", OPERATOR_TYPOGRAPHY.helper, "text-al-text-secondary")}>
          {props.onShowAllReviews !== undefined ? (
            <button
              type="button"
              className={cn("font-semibold", OPERATOR_LINK.nav)}
              data-testid="operator-home-recent-reviews-show-remaining"
              onClick={props.onShowAllReviews}
            >
              Show all {props.remainingReviewCount + props.runs.length} reviews
            </button>
          ) : (
            <Link
              href="/architecture/reviews"
              className={cn("font-semibold", OPERATOR_LINK.nav)}
              data-testid="operator-home-recent-reviews-show-remaining"
            >
              Show all {props.remainingReviewCount + props.runs.length} reviews
            </Link>
          )}
        </p>
      ) : null}
    </div>
  );
}
