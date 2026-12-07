"use client";

import { Suspense, useMemo } from "react";

import { isShowcaseStaticDemoRunId } from "@/lib/demo-run-canonical";
import type { ManifestSummary, RunSummary, RunTrustEvidenceCard } from "@/types/authority";

import { GoldenSponsorPackageWalkthroughDestinationDeferred } from "./run-detail-page-view-deferred-chunks";
import { ReviewPackageSponsorHandoffStrip } from "./ReviewPackageSponsorHandoffStrip";
import {
  resolveReviewPackagePrimaryAction,
  type ResolveReviewPackagePrimaryActionInput,
} from "./resolve-review-package-primary-action";

export type RunDetailReviewPackageSponsorHandoffGateProps = ResolveReviewPackagePrimaryActionInput & {
  readonly manifestId: string;
  readonly goldenManifestJsonForExport: unknown | null;
  readonly manifestSummary: ManifestSummary | null;
  readonly trustEvidenceCard: RunTrustEvidenceCard | null | undefined;
  readonly usedStaticDemoRun: boolean;
  readonly showExtendedSponsorBriefing: boolean;
  readonly lowExtractionConfidenceCount?: number;
  readonly enginesSucceeded?: number | null;
  readonly progressSummary?: RunSummary | null;
  readonly graphSnapshot?: unknown;
  readonly findingsSnapshot?: unknown;
  /** When supplied by the server composition layer, avoids a blank first paint before client resolve. */
  readonly showSponsorHandoff?: boolean;
};

function resolveShowSponsorHandoffFromPrimaryAction(
  input: ResolveReviewPackagePrimaryActionInput & { readonly manifestId: string },
): boolean {
  return (
    resolveReviewPackagePrimaryAction({
      runId: input.runId,
      manifestId: input.manifestId,
      hasCommitBlockingFailures: input.hasCommitBlockingFailures,
      blockingFindingCount: input.blockingFindingCount,
      buyerPolishedArtifactTable: input.buyerPolishedArtifactTable,
      operatorGovernanceDecision: input.operatorGovernanceDecision,
      manifestStatus: input.manifestStatus,
      runCompleted: input.runCompleted,
      nextAction: input.nextAction,
      feasibilityVerdictKind: input.feasibilityVerdictKind,
    }).kind === "send-to-sponsor"
  );
}

/** Renders sponsor handoff only when the primary-action resolver picks send-to-sponsor. */
export function RunDetailReviewPackageSponsorHandoffGate(
  props: RunDetailReviewPackageSponsorHandoffGateProps,
): React.JSX.Element | null {
  const showSponsorHandoff = useMemo(() => {
    if (props.showSponsorHandoff !== undefined) {
      return props.showSponsorHandoff;
    }

    return resolveShowSponsorHandoffFromPrimaryAction(props);
  }, [
    props.showSponsorHandoff,
    props.runId,
    props.manifestId,
    props.hasCommitBlockingFailures,
    props.blockingFindingCount,
    props.buyerPolishedArtifactTable,
    props.operatorGovernanceDecision,
    props.manifestStatus,
    props.runCompleted,
    props.nextAction,
    props.feasibilityVerdictKind,
  ]);

  if (!showSponsorHandoff) {
    return null;
  }

  return (
    <>
      <Suspense fallback={null}>
        <GoldenSponsorPackageWalkthroughDestinationDeferred
          showSampleWalkthroughDestination={
            props.usedStaticDemoRun || isShowcaseStaticDemoRunId(props.runId)
          }
        />
      </Suspense>
      <ReviewPackageSponsorHandoffStrip
        runId={props.runId}
        manifestId={props.manifestId}
        goldenManifestJsonForExport={props.goldenManifestJsonForExport}
        manifestSummary={props.manifestSummary}
        trustEvidenceCard={props.trustEvidenceCard}
        usedStaticDemoRun={props.usedStaticDemoRun}
        showExtendedSponsorBriefing={props.showExtendedSponsorBriefing}
        lowExtractionConfidenceCount={props.lowExtractionConfidenceCount}
        enginesSucceeded={props.enginesSucceeded ?? null}
        progressSummary={props.progressSummary ?? null}
        graphSnapshot={props.graphSnapshot ?? null}
        findingsSnapshot={props.findingsSnapshot ?? null}
      />
    </>
  );
}