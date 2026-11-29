"use client";

import type { ReactElement } from "react";

import { CorePilotReviewStatusUnavailable } from "@/components/CorePilotReviewStatusUnavailable";
import { useCorePilotCommitContextQuery } from "@/hooks/use-core-pilot-commit-context-query";
import { deriveCorePilotCommitProgressState } from "@/lib/core-pilot-commit-progress";

import {
  CorePilotNextStepsCommittedState,
  CorePilotNextStepsHasRunState,
  CorePilotNextStepsNoRunState,
} from "./CorePilotNextStepsCardStates";

/**
 * Core Pilot first-session status panel for operator home.
 *
 * Derives the active first-review checkpoint from commit-context signals and renders:
 * - Current first-review checkpoint
 * - Next action CTA
 * - "Skip for now" note naming advanced features to ignore
 * - Rescue link when blocked
 * - Run ID for support correlation when available
 *
 * Operate links remain secondary: only offered after a manifest is committed.
 */
export function CorePilotNextStepsCard(): ReactElement | null {
  const { data, isPending, isError } = useCorePilotCommitContextQuery();

  if (isPending) {
    return null;
  }

  if (isError || (data.reviewLookupUnavailable && !data.hasCommittedManifest)) {
    return <CorePilotReviewStatusUnavailable />;
  }

  const { hasCommittedManifest, latestRunId, firstCommittedRunId, latestRunReadyToFinalize } = data;
  const pilotState = deriveCorePilotCommitProgressState(hasCommittedManifest, latestRunId);

  const stateProps = {
    pilotState,
    latestRunId,
    firstCommittedRunId,
    latestRunReadyToFinalize,
  };

  if (pilotState === "committed") {
    return <CorePilotNextStepsCommittedState {...stateProps} />;
  }

  if (pilotState === "has-run") {
    return <CorePilotNextStepsHasRunState {...stateProps} />;
  }

  return <CorePilotNextStepsNoRunState {...stateProps} />;
}
