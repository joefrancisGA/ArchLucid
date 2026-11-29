import type { CorePilotCommitContext } from "@/lib/core-pilot-commit-context";

/** High-level Core Pilot position derived from commit-context signals (matches {@link CORE_PILOT_STEPS} pacing). */
export type CorePilotCommitProgressState = "no-run" | "has-run" | "committed";

export function deriveCorePilotCommitProgressState(
  hasCommittedManifest: boolean,
  latestRunId: string | null,
): CorePilotCommitProgressState {
  if (hasCommittedManifest) {
    return "committed";
  }

  if (latestRunId !== null) {
    return "has-run";
  }

  return "no-run";
}

export const CORE_PILOT_FIRST_REVIEW_CHECKPOINTS = [
  { id: "intake", label: "Intake" },
  { id: "execute", label: "Execute" },
  { id: "commit", label: "Finalize" },
  { id: "export", label: "Export" },
  { id: "sponsor-ready", label: "Export-ready" },
] as const;

export type FirstReviewCheckpointId = (typeof CORE_PILOT_FIRST_REVIEW_CHECKPOINTS)[number]["id"];

export function activeFirstReviewCheckpoint(
  state: CorePilotCommitProgressState,
  readyToFinalize: boolean,
  recordedExport = false,
): FirstReviewCheckpointId {
  switch (state) {
    case "no-run":
      return "intake";
    case "has-run":
      return readyToFinalize ? "commit" : "execute";
    case "committed":
      return recordedExport ? "sponsor-ready" : "export";
  }
}

export function firstReviewCheckpointLabel(id: FirstReviewCheckpointId): string {
  const index = CORE_PILOT_FIRST_REVIEW_CHECKPOINTS.findIndex((checkpoint) => checkpoint.id === id);
  return `Step ${index + 1} of ${CORE_PILOT_FIRST_REVIEW_CHECKPOINTS.length} · ${CORE_PILOT_FIRST_REVIEW_CHECKPOINTS[index]!.label}`;
}

export function corePilotStepBadgeLabel(
  state: CorePilotCommitProgressState,
  readyToFinalize: boolean,
  recordedExport = false,
): string {
  return firstReviewCheckpointLabel(activeFirstReviewCheckpoint(state, readyToFinalize, recordedExport));
}

export function corePilotCommitProgressFromContext(ctx: CorePilotCommitContext): CorePilotCommitProgressState {
  return deriveCorePilotCommitProgressState(ctx.hasCommittedManifest, ctx.latestRunId);
}
