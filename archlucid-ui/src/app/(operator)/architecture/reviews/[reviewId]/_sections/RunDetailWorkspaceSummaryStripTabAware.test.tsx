import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import {
  DECISION_SNAPSHOT_GOVERNANCE_UNAVAILABLE_LINE,
  DECISION_SNAPSHOT_GOVERNANCE_RUN_UNVERIFIED_LINE,
} from "@/lib/run-detail-workspace-derive/decision-snapshot-governance-honesty";

import { RunDetailWorkspaceSummaryStripTabAware } from "./RunDetailWorkspaceSummaryStripTabAware";

vi.mock("@/hooks/use-pilot-run-deltas-query", () => ({
  usePilotRunDeltasQuery: vi.fn(),
}));

import { usePilotRunDeltasQuery } from "@/hooks/use-pilot-run-deltas-query";

const baseProps = {
  runId: "customer-intake-modernization",
  reconcileGovernanceOutcomeForProofGate: true,
  liveRunRecordVerified: true,
  outcomeHeading: "Governance decision",
  reviewOutcome: "Passed",
  highestUnresolvedSeverity: "Error",
  findingsSummaryLine: "9 open",
  evidenceCoverageLine: "Evidence link count was not stored.",
  primaryConcern: "Example concern",
} as const;

describe("RunDetailWorkspaceSummaryStripTabAware", () => {
  it("withholds Passed when sponsor proof gate fails to load", () => {
    vi.mocked(usePilotRunDeltasQuery).mockReturnValue({
      isPending: false,
      isError: true,
    } as ReturnType<typeof usePilotRunDeltasQuery>);

    render(<RunDetailWorkspaceSummaryStripTabAware {...baseProps} />);

    expect(screen.getByTestId("run-detail-workspace-summary-governance-outcome")).toHaveTextContent(
      DECISION_SNAPSHOT_GOVERNANCE_UNAVAILABLE_LINE,
    );
    expect(screen.queryByText("Passed")).not.toBeInTheDocument();
  });

  it("withholds Passed when static demo shell renders without a live run record", () => {
    vi.mocked(usePilotRunDeltasQuery).mockReturnValue({
      isPending: false,
      isError: false,
    } as ReturnType<typeof usePilotRunDeltasQuery>);

    render(
      <RunDetailWorkspaceSummaryStripTabAware {...baseProps} liveRunRecordVerified={false} />,
    );

    expect(screen.getByTestId("run-detail-workspace-summary-governance-outcome")).toHaveTextContent(
      DECISION_SNAPSHOT_GOVERNANCE_RUN_UNVERIFIED_LINE,
    );
  });

  it("shows stored outcome when proof gate payload loads", () => {
    vi.mocked(usePilotRunDeltasQuery).mockReturnValue({
      isPending: false,
      isError: false,
    } as ReturnType<typeof usePilotRunDeltasQuery>);

    render(<RunDetailWorkspaceSummaryStripTabAware {...baseProps} />);

    expect(screen.getByTestId("run-detail-workspace-summary-governance-outcome")).toHaveTextContent("Passed");
  });
});