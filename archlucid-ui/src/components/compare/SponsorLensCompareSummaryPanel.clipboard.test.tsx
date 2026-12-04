import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";

import { SponsorLensCompareSummaryPanel } from "./SponsorLensCompareSummaryPanel";
import type { GoldenManifestComparison } from "@/types/comparison";

const golden: GoldenManifestComparison = {
  baseRunId: "base", targetRunId: "target",
  decisionChanges: [{ decisionKey: "region", baseValue: "east", targetValue: "west", changeType: "Modified" }],
  requirementChanges: [],
  securityChanges: [{ controlName: "boundary", baseStatus: "Pass", targetStatus: "Fail" }],
  topologyChanges: [], costChanges: [], summaryHighlights: [],
};

describe("Sponsor lens clipboard", () => {
  afterEach(() => vi.unstubAllGlobals());

  it("copies the execution caveat before a full sponsor summary and carries the unsealed warning", async () => {
    const writeText = vi.fn().mockResolvedValue(undefined);
    vi.stubGlobal("navigator", Object.assign(Object.create(navigator), { clipboard: { writeText } }));
    render(<SponsorLensCompareSummaryPanel golden={golden} governanceDiff={null} compareIncludesUnsealedReview
      executionModeHonesty={{ baselineMode: "Simulator", updatedMode: "Real", modesDiffer: true, anyNonReal: true,
        advisoryParagraph: "Baseline used simulated execution", modeUnavailable: false }} />);
    const bullets = screen.getByTestId("sponsor-lens-compare-bullets");
    expect(bullets.querySelectorAll("li")).toHaveLength(3);
    fireEvent.click(screen.getByRole("button", { name: "Copy sponsor summary" }));
    await waitFor(() => expect(screen.getByText("Summary copied")).toBeInTheDocument());
    const copied = writeText.mock.calls[0]?.[0] as string;
    const copiedBullets = copied.split("\n").filter((line) => line.startsWith("- "));
    expect(copiedBullets).toEqual(Array.from(bullets.querySelectorAll("li"), (bullet) => `- ${bullet.textContent}`));
    expect(copiedBullets[0]).toMatch(/baseline: Simulator, updated: Real.*directional only/i);
    expect(copied).toContain("at least one review is not sealed yet");
  });

  it("does not expose a copy button when there is no comparison", () => {
    render(<SponsorLensCompareSummaryPanel golden={null} governanceDiff={null} executionModeHonesty={null} />);
    expect(screen.queryByRole("button", { name: "Copy sponsor summary" })).toBeNull();
  });
});
