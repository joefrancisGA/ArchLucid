"use client";

import type { ReactElement } from "react";

import { ReviewInPipelineBanner } from "@/components/reviews/ReviewInPipelineBanner";
import { RunDetailInFlightDeskChrome } from "@/components/reviews/RunDetailInFlightDeskChrome";
import type { ReviewPipelineDiagnosticContext } from "@/lib/review-pipeline-stall-diagnosis";
import type { RunSummary } from "@/types/authority";

export type RunDetailInFlightPipelineChromeProps = {
  readonly runId: string;
  readonly architectureId?: string | null;
  readonly initialSummary: RunSummary | null;
  readonly diagnosticContext?: ReviewPipelineDiagnosticContext | null;
};

/**
 * PP-01 — single client entry for in-flight desk chrome + pipeline banner so the
 * tabbed resolver can defer both without sync-importing ReviewDetailWorkspace.
 */
export function RunDetailInFlightPipelineChrome(
  props: RunDetailInFlightPipelineChromeProps,
): ReactElement | null {
  return (
    <RunDetailInFlightDeskChrome
      runId={props.runId}
      architectureId={props.architectureId}
      pipelineBanner={
        <ReviewInPipelineBanner
          runId={props.runId}
          initialSummary={props.initialSummary}
          diagnosticContext={props.diagnosticContext}
        />
      }
    />
  );
}
