import { describe, expect, it } from "vitest";

import {
  DECISION_SNAPSHOT_GOVERNANCE_UNAVAILABLE_LINE,
  DECISION_SNAPSHOT_GOVERNANCE_RUN_UNVERIFIED_LINE,
  DECISION_SNAPSHOT_GOVERNANCE_VERIFYING_LINE,
  decisionSnapshotGovernanceOutcomeHeadline,
  decisionSnapshotGovernanceOutcomeImpliesPassGate,
  reconcileDecisionSnapshotGovernanceOutcome,
  reconcileWorkspaceStatusForStaticDemoShell,
  STATIC_DEMO_WORKSPACE_STATUS_LABEL,
} from "./decision-snapshot-governance-honesty";

describe("decision-snapshot-governance-honesty", () => {
  it("extracts the headline before blocking-finding suffix", () => {
    expect(decisionSnapshotGovernanceOutcomeHeadline("Passed · blocked by 2 unresolved findings")).toBe("Passed");
  });

  it("treats Passed and Approved variants as optimistic pass gates", () => {
    expect(decisionSnapshotGovernanceOutcomeImpliesPassGate("Passed")).toBe(true);
    expect(decisionSnapshotGovernanceOutcomeImpliesPassGate("Approved with monitoring")).toBe(true);
    expect(decisionSnapshotGovernanceOutcomeImpliesPassGate("Failed")).toBe(false);
    expect(decisionSnapshotGovernanceOutcomeImpliesPassGate("Pending · blocked by 1 unresolved finding")).toBe(false);
  });

  it("replaces optimistic pass labels while proof gate is unavailable", () => {
    expect(
      reconcileDecisionSnapshotGovernanceOutcome({
        governanceOutcomeLine: "Passed",
        proofGateLoadState: "unavailable",
      }),
    ).toBe(DECISION_SNAPSHOT_GOVERNANCE_UNAVAILABLE_LINE);
  });

  it("shows verifying copy while proof gate is pending", () => {
    expect(
      reconcileDecisionSnapshotGovernanceOutcome({
        governanceOutcomeLine: "Passed · blocked by 1 unresolved finding",
        proofGateLoadState: "pending",
      }),
    ).toBe(DECISION_SNAPSHOT_GOVERNANCE_VERIFYING_LINE);
  });

  it("keeps Failed labels when proof gate did not load", () => {
    expect(
      reconcileDecisionSnapshotGovernanceOutcome({
        governanceOutcomeLine: "Failed",
        proofGateLoadState: "unavailable",
      }),
    ).toBe("Failed");
  });

  it("prefers live-record unverified over proof unavailable", () => {
    expect(
      reconcileDecisionSnapshotGovernanceOutcome({
        governanceOutcomeLine: "Passed",
        proofGateLoadState: "unavailable",
        liveRunRecordVerified: false,
      }),
    ).toBe(DECISION_SNAPSHOT_GOVERNANCE_RUN_UNVERIFIED_LINE);
  });

  it("downgrades Approved header tags when static demo shell is used", () => {
    expect(
      reconcileWorkspaceStatusForStaticDemoShell(
        { label: "Approved", kind: "approved", statusTagKind: "ready" },
        true,
      ),
    ).toEqual({
      label: STATIC_DEMO_WORKSPACE_STATUS_LABEL,
      kind: "approved",
      statusTagKind: "needs-attention",
    });
  });

  it("restores stored outcome after proof gate loads", () => {
    expect(
      reconcileDecisionSnapshotGovernanceOutcome({
        governanceOutcomeLine: "Passed",
        proofGateLoadState: "loaded",
      }),
    ).toBe("Passed");
  });
});