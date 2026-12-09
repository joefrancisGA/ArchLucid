import type { RunDetailWorkspaceStatus } from "./types";

export const DECISION_SNAPSHOT_GOVERNANCE_UNAVAILABLE_LINE =
  "Unavailable — sponsor proof gate did not load" as const;

export const DECISION_SNAPSHOT_GOVERNANCE_VERIFYING_LINE =
  "Verifying sponsor proof gate…" as const;

export const DECISION_SNAPSHOT_GOVERNANCE_RUN_UNVERIFIED_LINE =
  "Unavailable — live review record could not be verified" as const;

export type DecisionSnapshotProofGateLoadState = "pending" | "loaded" | "unavailable";

/** Headline segment before the first middle dot (blocking-finding suffix). */
export function decisionSnapshotGovernanceOutcomeHeadline(outcomeLine: string): string {
  const trimmed = outcomeLine.trim();
  const dotIndex = trimmed.indexOf(" · ");

  if (dotIndex < 0) {
    return trimmed;
  }

  return trimmed.slice(0, dotIndex).trim();
}

/** Labels that read as a clean gate pass without stored sponsor-proof disposition. */
export function decisionSnapshotGovernanceOutcomeImpliesPassGate(outcomeLine: string): boolean {
  const head = decisionSnapshotGovernanceOutcomeHeadline(outcomeLine);

  if (head.length === 0) {
    return false;
  }

  if (head === "Passed") {
    return true;
  }

  if (/^approved\b/i.test(head)) {
    return true;
  }

  return false;
}

export const STATIC_DEMO_WORKSPACE_STATUS_LABEL =
  "Sample review · live record unverified" as const;

/** Header status tag must not read as production Approved when the shell is static-only. */
export function reconcileWorkspaceStatusForStaticDemoShell(
  status: RunDetailWorkspaceStatus,
  usedStaticDemoRun: boolean,
): RunDetailWorkspaceStatus {
  if (!usedStaticDemoRun) {
    return status;
  }

  const optimisticProductionSeal =
    status.kind === "approved"
    || (status.kind === "finalized" && status.statusTagKind === "ready");

  if (!optimisticProductionSeal) {
    return status;
  }

  return {
    label: STATIC_DEMO_WORKSPACE_STATUS_LABEL,
    kind: status.kind,
    statusTagKind: "needs-attention",
  };
}

export function reconcileDecisionSnapshotGovernanceOutcome(input: {
  readonly governanceOutcomeLine: string;
  readonly proofGateLoadState: DecisionSnapshotProofGateLoadState;
  readonly liveRunRecordVerified?: boolean;
}): string {
  const impliesPass = decisionSnapshotGovernanceOutcomeImpliesPassGate(input.governanceOutcomeLine);

  if (input.liveRunRecordVerified === false && impliesPass) {
    return DECISION_SNAPSHOT_GOVERNANCE_RUN_UNVERIFIED_LINE;
  }

  if (input.proofGateLoadState === "unavailable" && impliesPass) {
    return DECISION_SNAPSHOT_GOVERNANCE_UNAVAILABLE_LINE;
  }

  if (input.proofGateLoadState === "pending" && impliesPass) {
    return DECISION_SNAPSHOT_GOVERNANCE_VERIFYING_LINE;
  }

  return input.governanceOutcomeLine;
}