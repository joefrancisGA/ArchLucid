import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { RunDetailReviewPackageSponsorHandoffGate } from "./RunDetailReviewPackageSponsorHandoffGate";

vi.mock("./run-detail-page-view-deferred-chunks", () => ({
  GoldenSponsorPackageWalkthroughDestinationDeferred: () => null,
}));

vi.mock("./ReviewPackageSponsorHandoffStrip", () => ({
  ReviewPackageSponsorHandoffStrip: () => <div data-testid="sponsor-handoff-strip" />,
}));

const finalizedHandoffInput = {
  runId: "run-final",
  manifestId: "manifest-1",
  hasCommitBlockingFailures: false,
  blockingFindingCount: 0,
  buyerPolishedArtifactTable: true,
  operatorGovernanceDecision: null,
  manifestStatus: "Finalized",
  runCompleted: true,
  goldenManifestJsonForExport: null,
  manifestSummary: null,
  trustEvidenceCard: null,
  usedStaticDemoRun: false,
  showExtendedSponsorBriefing: true,
} as const;

describe("RunDetailReviewPackageSponsorHandoffGate", () => {
  it("renders sponsor handoff on the first paint for send-to-sponsor primary action", () => {
    render(<RunDetailReviewPackageSponsorHandoffGate {...finalizedHandoffInput} />);

    expect(screen.getByTestId("sponsor-handoff-strip")).toBeInTheDocument();
  });

  it("respects showSponsorHandoff=false without waiting on client resolve", () => {
    render(<RunDetailReviewPackageSponsorHandoffGate {...finalizedHandoffInput} showSponsorHandoff={false} />);

    expect(screen.queryByTestId("sponsor-handoff-strip")).toBeNull();
  });

  it("respects showSponsorHandoff=true on the first paint", () => {
    render(
      <RunDetailReviewPackageSponsorHandoffGate
        {...finalizedHandoffInput}
        manifestStatus="Draft"
        showSponsorHandoff={true}
      />,
    );

    expect(screen.getByTestId("sponsor-handoff-strip")).toBeInTheDocument();
  });
});