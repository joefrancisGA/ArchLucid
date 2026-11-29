import type { EnterpriseStatusKind } from "@/lib/design-tokens";
import {
  activeFirstReviewCheckpoint,
  CORE_PILOT_FIRST_REVIEW_CHECKPOINTS,
  type CorePilotCommitProgressState,
  type FirstReviewCheckpointId,
} from "@/lib/core-pilot-commit-progress";
import { resolveOperatorScopedRunReviewHref } from "@/lib/operator-scoped-run-review-href";
import { SPONSOR_DASHBOARD_HREF } from "@/lib/sponsor-dashboard-route";

export type FirstReviewCheckpointStatus = "complete" | "active" | "pending";

export type FirstReviewCheckpoint = {
  readonly id: FirstReviewCheckpointId;
  readonly label: string;
  readonly href: string;
  readonly status: FirstReviewCheckpointStatus;
};

export function buildFirstReviewCheckpointStrip(
  pilotState: CorePilotCommitProgressState,
  latestRunId: string | null,
  firstCommittedRunId: string | null,
  latestRunReadyToFinalize: boolean,
  hasRecordedFirstReviewExport = false,
): readonly FirstReviewCheckpoint[] {
  const reviewHref =
    latestRunId !== null ? resolveOperatorScopedRunReviewHref(latestRunId) : "/architecture/reviews";
  const committedReviewHref =
    firstCommittedRunId !== null
      ? resolveOperatorScopedRunReviewHref(firstCommittedRunId)
      : "/architecture/reviews";

  const activeId = activeFirstReviewCheckpoint(pilotState, latestRunReadyToFinalize, hasRecordedFirstReviewExport);
  const activeIndex = CORE_PILOT_FIRST_REVIEW_CHECKPOINTS.findIndex((checkpoint) => checkpoint.id === activeId);
  const hrefById: Record<FirstReviewCheckpointId, string> = {
    intake: "/architecture/reviews/new",
    execute: reviewHref,
    commit: reviewHref,
    export: committedReviewHref,
    "sponsor-ready": SPONSOR_DASHBOARD_HREF,
  };

  return CORE_PILOT_FIRST_REVIEW_CHECKPOINTS.map((checkpoint, index): FirstReviewCheckpoint => ({
    ...checkpoint,
    href: hrefById[checkpoint.id],
    status: index < activeIndex ? "complete" : index === activeIndex ? "active" : "pending",
  }));
}

export function checkpointNextAction(
  activeCheckpointId: FirstReviewCheckpointId,
  latestRunId: string | null,
): string {
  switch (activeCheckpointId) {
    case "intake":
      return "Next action: start your first architecture request so execution can begin.";
    case "execute":
      return latestRunId === null
        ? "Next action: open Reviews and run Execute to generate findings."
        : "Next action: open this review and run Execute to generate findings.";
    case "commit":
      return "Next action: open review detail and finalize the architecture review.";
    case "export":
      return "Next action: export sponsor-facing markdown or PDF from review detail.";
    case "sponsor-ready":
      return "Next action: open Report and use the sponsor report for sponsor readout.";
  }
}

export function statusChipLabel(status: FirstReviewCheckpointStatus): string {
  switch (status) {
    case "complete":
      return "Complete";
    case "active":
      return "In progress";
    case "pending":
      return "Upcoming";
  }
}

export function statusChipKind(status: FirstReviewCheckpointStatus): EnterpriseStatusKind {
  if (status === "complete") {
    return "ready";
  }

  if (status === "active") {
    return "in-progress";
  }

  return "neutral";
}
