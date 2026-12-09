"use client";

import { useMemo } from "react";

import { usePilotRunDeltasQuery } from "@/hooks/use-pilot-run-deltas-query";
import {
  reconcileDecisionSnapshotGovernanceOutcome,
  type DecisionSnapshotProofGateLoadState,
} from "@/lib/run-detail-workspace-derive/decision-snapshot-governance-honesty";

import {
  RunDetailWorkspaceSummaryStrip,
  type RunDetailWorkspaceSummaryStripProps,
} from "./RunDetailWorkspaceChrome";

export type RunDetailWorkspaceSummaryStripTabAwareProps = RunDetailWorkspaceSummaryStripProps & {
  readonly runId: string;
  /** When false, proof-gate reconciliation applies only to governance (manifest) lines. */
  readonly reconcileGovernanceOutcomeForProofGate: boolean;
  /** When false, optimistic pass labels are withheld while static demo shell renders without live record. */
  readonly liveRunRecordVerified: boolean;
};

/** Deferred-import wrapper — reconciles governance snapshot with sponsor proof load honesty. */
export function RunDetailWorkspaceSummaryStripTabAware(
  props: RunDetailWorkspaceSummaryStripTabAwareProps,
): React.JSX.Element {
  const { reconcileGovernanceOutcomeForProofGate, liveRunRecordVerified, runId, reviewOutcome, ...stripProps } =
    props;
  const pilotDeltasQuery = usePilotRunDeltasQuery(runId, {
    enabled: reconcileGovernanceOutcomeForProofGate,
  });

  const proofGateLoadState: DecisionSnapshotProofGateLoadState = useMemo(() => {
    if (!reconcileGovernanceOutcomeForProofGate) {
      return "loaded";
    }

    if (pilotDeltasQuery.isPending) {
      return "pending";
    }

    if (pilotDeltasQuery.isError) {
      return "unavailable";
    }

    return "loaded";
  }, [pilotDeltasQuery.isError, pilotDeltasQuery.isPending, reconcileGovernanceOutcomeForProofGate]);

  const honestReviewOutcome = useMemo(
    () =>
      reconcileGovernanceOutcomeForProofGate
        ? reconcileDecisionSnapshotGovernanceOutcome({
            governanceOutcomeLine: reviewOutcome,
            proofGateLoadState,
            liveRunRecordVerified,
          })
        : reviewOutcome,
    [liveRunRecordVerified, proofGateLoadState, reconcileGovernanceOutcomeForProofGate, reviewOutcome],
  );

  return (
    <RunDetailWorkspaceSummaryStrip
      {...stripProps}
      reviewOutcome={honestReviewOutcome}
      governanceOutcomeEmphasizeAttention={
        honestReviewOutcome !== reviewOutcome.trim()
      }
    />
  );
}