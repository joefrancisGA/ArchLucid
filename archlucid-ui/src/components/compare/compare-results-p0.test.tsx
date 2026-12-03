import { render, screen } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { CompareResultsPanel } from "@/app/(operator)/insights/compare-two-reviews/_sections/CompareResultsPanel";
import { CompareComparisonTrustBanner } from "@/components/compare/CompareComparisonTrustBanner";
import { CompareVerdictSummary } from "@/components/compare/CompareVerdictSummary";
import { SponsorLensCompareSummaryPanel } from "@/components/compare/SponsorLensCompareSummaryPanel";
import { COMPARE_VERDICT_ZERO_CHANGES_TEACHING } from "@/lib/compare-empty-diff-teaching";
import { COMPARE_VERDICT_SUMMARY_ONE_UNSEALED_NOT_LOAD_FAILURE_LINE } from "@/lib/architecture/compare-verdict-summary-one-unsealed-not-load-failure-copy";
import { COMPARE_VERDICT_ZERO_CHANGES_ONE_UNSEALED_NOT_LOAD_FAILURE_LINE } from "@/lib/architecture/compare-verdict-zero-changes-one-unsealed-not-load-failure-copy";
import { COMPARE_SPONSOR_LENS_ONE_UNSEALED_NOT_LOAD_FAILURE_LINE } from "@/lib/architecture/compare-sponsor-lens-one-unsealed-not-load-failure-copy";
import type { GoldenManifestComparison } from "@/types/comparison";

vi.mock("@/app/(operator)/insights/compare-two-reviews/_sections/useCompareGovernanceDiff", () => ({
  useCompareGovernanceDiff: () => ({
    loading: false,
    view: {
      usesCurrentEffectiveOnly: true,
      baseline: { atCommit: null, currentEffective: null },
      updated: { atCommit: null, currentEffective: null },
    },
    softFailureMessage: null,
  }),
}));

vi.mock("@/app/(operator)/insights/compare-two-reviews/_sections/CompareFindingCorrelationSection", () => ({
  CompareFindingCorrelationSection: () => null,
}));

vi.mock("@/app/(operator)/insights/compare-two-reviews/_sections/CompareGovernanceDiffSection", () => ({
  CompareGovernanceDiffSection: () => null,
}));

vi.mock("@/components/compare/CompareRawManifestDiffSection", () => ({
  CompareRawManifestDiffSection: () => null,
}));

vi.mock("@/components/compare/StructuredComparisonView", () => ({
  StructuredComparisonView: () => null,
}));

const goldenWithDeltas: GoldenManifestComparison = {
  baseRunId: "run-base",
  targetRunId: "run-target",
  decisionChanges: [
    {
      decisionKey: "deploy-region",
      baseValue: "east",
      targetValue: "west",
      changeType: "Modified",
    },
  ],
  requirementChanges: [],
  securityChanges: [],
  topologyChanges: [],
  costChanges: [],
  summaryHighlights: ["Region changed for residency"],
  totalDeltaCount: 1,
};

describe("Compare verdict and trust banner", () => {
  beforeEach(() => {
    vi.clearAllMocks();
  });

  it("CompareVerdictSummary surfaces total changes, category counts, and top change highlight", () => {
    render(<CompareVerdictSummary golden={goldenWithDeltas} />);

    expect(screen.getByTestId("compare-verdict-summary")).toHaveTextContent("Total changes:");
    expect(screen.getByTestId("compare-verdict-summary")).toHaveTextContent("1");
    expect(screen.getByTestId("compare-verdict-category-counts")).toHaveTextContent("Decisions");
    expect(screen.getByTestId("compare-top-change-highlight")).toHaveTextContent("Region changed for residency");
    expect(screen.getByTestId("compare-top-change-highlight")).toHaveTextContent("from structured comparison summary");
    expect(screen.getByTestId("compare-verdict-delta-counts-two-sealed")).toBeInTheDocument();
    expect(screen.queryByTestId("compare-verdict-zero-changes-teaching")).not.toBeInTheDocument();
  });

  it("CompareVerdictSummary mounts unsealed honesty when deltas exist and compare includes unsealed review", () => {
    render(<CompareVerdictSummary golden={goldenWithDeltas} compareIncludesUnsealedReview />);

    expect(screen.getByTestId("compare-verdict-summary-one-unsealed-not-load-failure")).toHaveTextContent(
      COMPARE_VERDICT_SUMMARY_ONE_UNSEALED_NOT_LOAD_FAILURE_LINE,
    );
  });

  it("CompareVerdictSummary teaches next steps when total changes are zero", () => {
    const emptyGolden: GoldenManifestComparison = {
      ...goldenWithDeltas,
      decisionChanges: [],
      summaryHighlights: [],
      totalDeltaCount: 0,
    };

    render(<CompareVerdictSummary golden={emptyGolden} />);

    expect(screen.getByTestId("compare-verdict-zero-changes-teaching")).toHaveTextContent(
      COMPARE_VERDICT_ZERO_CHANGES_TEACHING,
    );
  });

  it("CompareVerdictSummary mounts zero-changes unsealed honesty", () => {
    const emptyGolden: GoldenManifestComparison = {
      ...goldenWithDeltas,
      decisionChanges: [],
      summaryHighlights: [],
      totalDeltaCount: 0,
    };

    render(<CompareVerdictSummary golden={emptyGolden} compareIncludesUnsealedReview />);

    expect(screen.getByTestId("compare-verdict-zero-changes-one-unsealed-not-load-failure")).toHaveTextContent(
      COMPARE_VERDICT_ZERO_CHANGES_ONE_UNSEALED_NOT_LOAD_FAILURE_LINE,
    );
  });

  it("SponsorLensCompareSummaryPanel mounts unsealed honesty", () => {
    render(
      <SponsorLensCompareSummaryPanel
        golden={goldenWithDeltas}
        executionModeHonesty={null}
        governanceDiff={null}
        compareIncludesUnsealedReview
      />,
    );

    expect(screen.getByTestId("sponsor-lens-compare-one-unsealed-not-load-failure")).toHaveTextContent(
      COMPARE_SPONSOR_LENS_ONE_UNSEALED_NOT_LOAD_FAILURE_LINE,
    );
  });

  it("SponsorLensCompareSummaryPanel renders sponsor lens bullets above technical verdict", () => {
    render(
      <SponsorLensCompareSummaryPanel
        golden={goldenWithDeltas}
        executionModeHonesty={null}
        governanceDiff={null}
      />,
    );

    expect(screen.getByTestId("sponsor-lens-compare-summary")).toHaveTextContent("Sponsor lens");
    expect(screen.getByTestId("sponsor-lens-compare-bullets")).toBeInTheDocument();
  });

  it("CompareComparisonTrustBanner keeps medium-severity governance caveat visible without expanding", () => {
    render(
      <CompareComparisonTrustBanner
        executionModeHonesty={null}
        usesCurrentEffectiveOnly
        hasAiNarrative
      />,
    );

    expect(screen.getByTestId("compare-comparison-trust-banner")).toBeInTheDocument();
    expect(screen.getByTestId("compare-trust-visible-items")).toHaveTextContent(
      "Policy diff uses current effective policy only",
    );
    expect(screen.getByText("Caution")).toBeInTheDocument();
  });

  it("keeps trust banner and verdict when selections are stale but golden results remain", () => {
    render(
      <CompareResultsPanel
        showStaleInputsWarning
        lastComparedPair={{ left: "run-base", right: "run-target" }}
        leftPickedSummary={null}
        rightPickedSummary={null}
        loading={false}
        leftTrim="run-other"
        rightTrim="run-target"
        aiLoading={false}
        legacyFailure={null}
        legacyMalformed={null}
        goldenFailure={null}
        goldenMalformed={null}
        aiFailure={null}
        aiMalformed={null}
        hasResultsToNavigate={false}
        golden={goldenWithDeltas}
        result={null}
        aiExplanation={null}
        comparisonNarrative={null}
        comparisonNarrativeLoading={false}
        buyerPolished
      />,
    );

    expect(screen.getByTestId("compare-comparison-trust-banner")).toBeInTheDocument();
    expect(screen.getByTestId("compare-verdict-summary")).toBeInTheDocument();
    expect(screen.getAllByText("Policy diff uses current effective policy only").length).toBeGreaterThan(0);
    expect(screen.getByText("Selections no longer match the comparison shown here.")).toBeInTheDocument();
    expect(screen.getByTestId("compare-results-stale-inputs-not-load-failure")).toBeInTheDocument();
  });
});
