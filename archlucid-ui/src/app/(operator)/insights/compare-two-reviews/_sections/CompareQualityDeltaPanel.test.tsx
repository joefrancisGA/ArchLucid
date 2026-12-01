import { describe, expect, it } from "vitest";

import { COMPARE_VERDICT_PIPELINE_INCOMPLETE_NOT_LOAD_FAILURE_LINE } from "@/lib/architecture/compare-verdict-pipeline-incomplete-not-load-failure-copy";
import { CompareQualityDeltaPanel } from "@/app/(operator)/insights/compare-two-reviews/_sections/CompareQualityDeltaPanel";
import type { RunSummary } from "@/types/authority";
import { render, screen } from "@testing-library/react";

const zeroCounts = {
  unsupportedAssumptionsBefore: 0,
  unsupportedAssumptionsAfter: 0,
  highSeverityBefore: 0,
  highSeverityAfter: 0,
  uncoveredMandatoryBefore: 0,
  uncoveredMandatoryAfter: 0,
  evidenceBackedDecisionsBefore: 0,
  evidenceBackedDecisionsAfter: 0,
};

const incompleteRun = {
  runId: "run-1",
  projectId: "proj",
  createdUtc: "2026-01-01T00:00:00Z",
  authorityLifecyclePhase: "InProgress",
} satisfies RunSummary;

describe("CompareQualityDeltaPanel", () => {
  it("renders stratified delta rows", () => {
    render(
      <CompareQualityDeltaPanel
        counts={{
          unsupportedAssumptionsBefore: 9,
          unsupportedAssumptionsAfter: 2,
          highSeverityBefore: 7,
          highSeverityAfter: 1,
          uncoveredMandatoryBefore: 8,
          uncoveredMandatoryAfter: 2,
          evidenceBackedDecisionsBefore: 48,
          evidenceBackedDecisionsAfter: 86,
        }}
      />,
    );

    expect(screen.getByTestId("compare-quality-delta-panel")).toBeTruthy();
    expect(screen.getByText("Unsupported assumptions")).toBeTruthy();
    expect(screen.getByText("9 → 2")).toBeTruthy();
  });

  it("renders new-finding trust lane breakdown when provided", () => {
    render(
      <CompareQualityDeltaPanel
        counts={{
          unsupportedAssumptionsBefore: 1,
          unsupportedAssumptionsAfter: 0,
          highSeverityBefore: 1,
          highSeverityAfter: 0,
          uncoveredMandatoryBefore: 0,
          uncoveredMandatoryAfter: 0,
          evidenceBackedDecisionsBefore: 0,
          evidenceBackedDecisionsAfter: 1,
        }}
        newFindingTrustLanes={[{ label: "Policy / compliance engine", count: 2 }]}
      />,
    );

    expect(screen.getByTestId("compare-quality-delta-trust-lanes")).toBeTruthy();
    expect(screen.getByText("Policy / compliance engine")).toBeTruthy();
    expect(screen.getByText("2")).toBeTruthy();
  });

  it("mounts pipeline incomplete inside zero-counts unsealed block", () => {
    render(
      <CompareQualityDeltaPanel
        compareIncludesUnsealedReview
        counts={zeroCounts}
        baselinePickedSummary={incompleteRun}
        updatedPickedSummary={null}
      />,
    );

    expect(screen.getByTestId("compare-quality-delta-zero-counts-one-unsealed")).toBeTruthy();
    expect(screen.getByTestId("compare-verdict-pipeline-incomplete-not-load-failure")).toHaveTextContent(
      COMPARE_VERDICT_PIPELINE_INCOMPLETE_NOT_LOAD_FAILURE_LINE,
    );
  });

  it("mounts non-zero unsealed honesty when compare includes unsealed review", () => {
    render(
      <CompareQualityDeltaPanel
        compareIncludesUnsealedReview
        counts={{
          unsupportedAssumptionsBefore: 2,
          unsupportedAssumptionsAfter: 1,
          highSeverityBefore: 1,
          highSeverityAfter: 0,
          uncoveredMandatoryBefore: 0,
          uncoveredMandatoryAfter: 0,
          evidenceBackedDecisionsBefore: 1,
          evidenceBackedDecisionsAfter: 2,
        }}
      />,
    );

    expect(screen.getByTestId("compare-quality-delta-nonzero-one-unsealed-not-load-failure")).toBeTruthy();
  });
});
