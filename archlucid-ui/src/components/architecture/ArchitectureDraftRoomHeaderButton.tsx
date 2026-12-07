"use client";

import { useRouter } from "next/navigation";
import { useMemo } from "react";

import { OperatorApiProblem } from "@/components/operator/OperatorApiProblem";
import { Button } from "@/components/ui/button";
import { Skeleton } from "@/components/ui/skeleton";
import { useWorkspaceMode } from "@/components/WorkspaceModeProvider";
import { useRunSummaryQuery } from "@/hooks/use-run-summary-query";
import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import {
  deriveRunDetailWorkspaceStatus,
  isReviewPipelineIncomplete,
} from "@/lib/run-detail-workspace-derive";
import { runCollateralSealedManifestCopyBlockedReason } from "@/lib/runs/run-collateral-sealed-manifest-guard";
import { resolveWorkingRoomElicitationHref } from "@/lib/reviews/review-room-elicitation-url";
import { cn } from "@/lib/utils";

export type ArchitectureDraftRoomHeaderButtonProps = {
  readonly linkedReviewId: string | null;
  readonly parentArchitectureId?: string | null;
};

/** Architecture draft desk Room entry — hands off to linked review elicitation (DR-16). */
export function ArchitectureDraftRoomHeaderButton(
  props: ArchitectureDraftRoomHeaderButtonProps,
): React.JSX.Element | null {
  const router = useRouter();
  const { isWorkingMode } = useWorkspaceMode();
  const linkedReviewId = props.linkedReviewId?.trim() ?? "";
  const runSummaryQuery = useRunSummaryQuery(linkedReviewId, {
    enabled: linkedReviewId.length > 0,
  });

  const reviewCompleted = useMemo(() => {
    if (runSummaryQuery.data === undefined) {
      return false;
    }

    const workspaceStatus = deriveRunDetailWorkspaceStatus({
      run: runSummaryQuery.data,
      manifestId: runSummaryQuery.data.goldenManifestId ?? runSummaryQuery.data.currentManifestVersion ?? null,
      manifestStatus: null,
      showProgressTracker: false,
      operatorGovernanceDecision: null,
      buyerPolishedArtifactTable: false,
    });

    return !isReviewPipelineIncomplete(workspaceStatus);
  }, [runSummaryQuery.data]);

  const manifestVersion =
    runSummaryQuery.data?.goldenManifestId?.trim()
    || runSummaryQuery.data?.currentManifestVersion?.trim()
    || null;

  const sealedManifestBlockedReason = linkedReviewId.length > 0
    ? runCollateralSealedManifestCopyBlockedReason({
        runId: linkedReviewId,
        manifestVersion,
      })
    : null;

  if (!isWorkingMode || linkedReviewId.length === 0) {
    return null;
  }

  if (runSummaryQuery.isLoading) {
    return (
      <div
        role="status"
        aria-busy="true"
        aria-label="Loading linked review for Room"
        data-testid="architecture-draft-room-loading"
        className="inline-flex"
      >
        <Skeleton className="h-8 w-16" />
      </div>
    );
  }

  if (runSummaryQuery.isError) {
    return (
      <div data-testid="architecture-draft-room-summary-error" className="max-w-md">
        {runSummaryQuery.failure !== null ? <OperatorApiProblem failure={runSummaryQuery.failure} /> : (
          <p className={cn("m-0 text-rose-700 dark:text-rose-300", OPERATOR_TYPOGRAPHY.helper)} role="alert">
            Linked review summary could not be loaded.
          </p>
        )}
        <Button
          type="button"
          variant="outline"
          size="sm"
          className="mt-2"
          onClick={() => {
            void runSummaryQuery.refetch();
          }}
        >
          Retry
        </Button>
      </div>
    );
  }

  if (!reviewCompleted) {
    return null;
  }

  if (sealedManifestBlockedReason !== null) {
    return (
      <p
        role="alert"
        className={cn("m-0 text-rose-700 dark:text-rose-300", OPERATOR_TYPOGRAPHY.helper)}
        data-testid="architecture-draft-room-blocked-reason"
      >
        {sealedManifestBlockedReason}
      </p>
    );
  }

  return (
    <Button
      type="button"
      variant="outline"
      size="sm"
      data-testid="review-room-enter"
      onClick={() => {
        router.push(
          resolveWorkingRoomElicitationHref({
            architectureId: props.parentArchitectureId,
            runId: linkedReviewId,
          }),
        );
      }}
    >
      Room
    </Button>
  );
}
