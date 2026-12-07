"use client";

import type { ReactElement } from "react";

import { RunDetailInfeasibleDecisionLead } from "@/app/(operator)/architecture/reviews/[reviewId]/_sections/RunDetailInfeasibleDecisionLead";
import { OperatorApiProblem } from "@/components/operator/OperatorApiProblem";
import { AskRunCoverageHonestyStrip } from "@/components/ask/AskRunCoverageHonestyStrip";
import { useAskRunCoverageHonestyQuery } from "@/hooks/use-ask-run-coverage-honesty-query";
import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { sponsorReviewCoverageHonestyApplies } from "@/lib/sponsor/sponsor-review-coverage-honesty";
import { cn } from "@/lib/utils";

export type SponsorDashboardReviewCoverageHonestyStripProps = {
  readonly runId: string;
};

/** Hoists quiet-engine / skipped-MUST / infeasible honesty above sponsor KPIs (WA-08). */
export function SponsorDashboardReviewCoverageHonestyStrip(
  props: SponsorDashboardReviewCoverageHonestyStripProps,
): ReactElement | null {
  const trimmedRunId = props.runId.trim();
  const query = useAskRunCoverageHonestyQuery(trimmedRunId, {
    enabled: trimmedRunId.length > 0,
  });

  if (trimmedRunId.length === 0) {
    return null;
  }

  if (query.isError) {
    return (
      <div className="space-y-2" data-testid="sponsor-dashboard-review-coverage-honesty-blocked">
        {query.failure ? <OperatorApiProblem failure={query.failure} variant="warning" /> : null}
        {query.blockedReason ? (
          <p className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}>{query.blockedReason}</p>
        ) : null}
      </div>
    );
  }

  if (query.isLoading && query.data === undefined) {
    return (
      <p
        className={cn("m-0 text-al-text-secondary", OPERATOR_TYPOGRAPHY.helper)}
        data-testid="sponsor-dashboard-review-coverage-honesty-loading"
      >
        Loading review coverage honesty…
      </p>
    );
  }

  if (query.data === undefined) {
    return null;
  }

  const inputs = {
    runId: trimmedRunId,
    progressSummary: query.data.progressSummary,
    manifestSummary: query.data.manifestSummary,
    graphSnapshot: query.data.buyerSummary.graphSnapshot,
  };

  if (!sponsorReviewCoverageHonestyApplies(inputs)) {
    return null;
  }

  return (
    <div className="space-y-3" data-testid="sponsor-dashboard-review-coverage-honesty">
      <RunDetailInfeasibleDecisionLead
        feasibilityVerdict={query.data.manifestSummary?.feasibilityVerdict ?? null}
        runId={trimmedRunId}
      />
      <AskRunCoverageHonestyStrip runId={trimmedRunId} />
    </div>
  );
}
