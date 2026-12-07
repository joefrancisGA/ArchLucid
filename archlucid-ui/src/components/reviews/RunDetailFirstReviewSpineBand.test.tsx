import { fireEvent, render, screen, within } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

vi.mock("@/hooks/use-operator-scope-query-key", () => ({
  useOperatorScopeQueryKey: () => ({
    tenantId: "tenant-1",
    workspaceId: "ws-1",
    projectId: "project-1",
  }),
}));

import { RunDetailFirstReviewSpineBand } from "./RunDetailFirstReviewSpineBand";
import {
  FIRST_REVIEW_SPINE_FINDINGS_SNAPSHOT_NOT_STORED,
  FIRST_REVIEW_SPINE_OPEN_GATE_NOT_STORED,
  type FirstReviewSpineBandSummary,
} from "@/lib/reviews/first-review-spine-band";
import { REVIEW_COGNITIVE_LOAD_NEXT_ACTION_FINDINGS_SNAPSHOT_NOT_STORED } from "@/lib/reviews/review-cognitive-load-copy";

function baseSummary(overrides: Partial<FirstReviewSpineBandSummary>): FirstReviewSpineBandSummary {
  return {
    gateOutcomeLabel: "Feasible",
    gateOutcomeTone: "success",
    gateOutcomeDetail: null,
    executionModeLabel: "Simulator",
    decisionGradeCount: 1,
    checklistCount: 0,
    uncitedCount: 0,
    evidenceReferenceCountNotStored: false,
    topFindingTitle: null,
    topFindingRankLabel: null,
    topFindingSeverityLabel: null,
    semanticSupportLine: null,
    showLaneBHonesty: false,
    treatmentSummaryLine: null,
    recordedDispositionCount: 0,
    openDecisionGradeDispositionCount: 0,
    showDispositionNextAction: false,
    classificationCountsStored: true,
    dispositionCountsStored: true,
    showTopFindingRow: false,
    topFindingId: null,
    topFindingPolicyMapped: false,
    openGateLabel: null,
    openGateNextAction: null,
    openGateHref: null,
    openGateReviewTab: null,
    ...overrides,
  };
}

describe("RunDetailFirstReviewSpineBand", () => {
  it("links uncommitted review gates to the review-package tab", () => {
    render(
      <RunDetailFirstReviewSpineBand
        runId="run-abc"
        summary={baseSummary({
          openGateLabel: "Uncommitted review",
          openGateNextAction: "Review the package and commit it when ready.",
          openGateReviewTab: "review-package",
        })}
        openGateNavigationInput={{
          findings: [],
          hasFindingsSnapshot: true,
          reviewHasGoldenManifest: false,
        }}
      />,
    );

    expect(screen.getByTestId("review-open-gate")).toHaveTextContent("Uncommitted review");
    expect(screen.getByTestId("review-open-gate")).toHaveTextContent(
      "Next action: Review the package and commit it when ready.",
    );
    expect(screen.getByTestId("run-detail-first-review-spine-open-gate-primary")).toHaveAttribute(
      "href",
      "/architecture/reviews/run-abc?reviewTab=review-package#run-detail-first-review-spine-review-package",
    );
    expect(screen.getByTestId("run-detail-first-review-spine-open-gate-primary")).toHaveTextContent(
      "Open gate: Uncommitted review",
    );
    expect(document.querySelectorAll("#run-detail-first-review-spine-review-package")).toHaveLength(1);
    expect(document.querySelectorAll("#run-detail-first-review-spine-findings")).toHaveLength(1);
  });

  it("shows the stored review snapshot", () => {
    render(
      <RunDetailFirstReviewSpineBand
        runId="run-abc"
        manifestVersion="v2026.11.12"
        summary={baseSummary({})}
        openGateNavigationInput={{
          findings: [],
          hasFindingsSnapshot: true,
          reviewHasGoldenManifest: true,
        }}
      />,
    );

    const drawer = screen.getByTestId("review-workspace-deferred-notifications-drawer");
    expect(within(drawer).getByText("Review snapshot: v2026.11.12")).toBeInTheDocument();
  });

  it("shows no open gate when the summary is clear", () => {
    render(<RunDetailFirstReviewSpineBand runId="run-abc" summary={baseSummary({})} />);

    expect(screen.getByTestId("review-open-gate")).toHaveTextContent(
      "No uncited finding or open decision-grade disposition is stored, and a committed package is stored. This is not an approval to build.",
    );
    expect(screen.getByTestId("review-cognitive-load-next-action")).toHaveTextContent("Open the sponsor packet");
    expect(screen.getByTestId("review-cognitive-load-primary")).toHaveAttribute(
      "href",
      "/architecture/reviews/run-abc?reviewTab=review-package",
    );
  });

  it("does not call the gate clear when evidence reference count was not stored", () => {
    render(
      <RunDetailFirstReviewSpineBand
        runId="run-abc"
        summary={baseSummary({ evidenceReferenceCountNotStored: true, openGateLabel: null })}
      />,
    );

    expect(screen.getByTestId("review-open-gate")).toHaveTextContent(
      "Evidence reference count was not stored. This spine does not call the gate clear.",
    );
  });

  it("uses nested review paths when architectureId is provided", () => {
    render(
      <RunDetailFirstReviewSpineBand
        runId="run-abc"
        architectureId="architecture-identity-001"
        summary={baseSummary({
          openGateLabel: "Uncommitted review",
          openGateNextAction: "Review the package and commit it when ready.",
          openGateReviewTab: "review-package",
        })}
        openGateNavigationInput={{
          findings: [],
          hasFindingsSnapshot: true,
          reviewHasGoldenManifest: false,
        }}
      />,
    );

    expect(screen.getByTestId("run-detail-first-review-spine-open-gate-primary")).toHaveAttribute(
      "href",
      "/architecture/architectures/architecture-identity-001/reviews/run-abc?reviewTab=review-package#run-detail-first-review-spine-review-package",
    );
  });

  it("links the top finding row into the findings workspace", () => {
    render(
      <RunDetailFirstReviewSpineBand
        runId="run-abc"
        summary={baseSummary({
          showTopFindingRow: true,
          topFindingId: "top-1",
          topFindingTitle: "Public storage exposure",
          topFindingRankLabel: "Highest stored severity:",
          topFindingSeverityLabel: "High",
        })}
        openGateNavigationInput={{
          findings: [],
          hasFindingsSnapshot: true,
          reviewHasGoldenManifest: true,
        }}
      />,
    );

    expect(screen.getByTestId("run-detail-first-review-spine-top-finding-link")).toHaveAttribute(
      "href",
      "/architecture/reviews/run-abc?reviewTab=findings&findingId=top-1&workbenchFocus=findings#run-detail-first-review-spine-findings",
    );
    expect(document.querySelectorAll("#run-detail-first-review-spine-findings")).toHaveLength(1);
    expect(document.querySelectorAll("#run-detail-first-review-spine-review-package")).toHaveLength(1);
  });

  it("names refresh-before-clear next action when findings snapshot was not stored", () => {
    render(
      <RunDetailFirstReviewSpineBand
        runId="run-abc"
        summary={baseSummary({
          gateOutcomeDetail: FIRST_REVIEW_SPINE_FINDINGS_SNAPSHOT_NOT_STORED,
          classificationCountsStored: false,
          dispositionCountsStored: false,
          openGateLabel: FIRST_REVIEW_SPINE_OPEN_GATE_NOT_STORED,
          evidenceReferenceCountNotStored: true,
        })}
        openGateNavigationInput={{
          findings: [],
          hasFindingsSnapshot: false,
          reviewHasGoldenManifest: true,
        }}
      />,
    );

    expect(screen.getByTestId("review-cognitive-load-next-action")).toHaveTextContent(
      REVIEW_COGNITIVE_LOAD_NEXT_ACTION_FINDINGS_SNAPSHOT_NOT_STORED,
    );
    expect(screen.getByTestId("review-open-gate")).toHaveTextContent(FIRST_REVIEW_SPINE_OPEN_GATE_NOT_STORED);
    expect(screen.queryByTestId("review-cognitive-load-primary")).not.toBeInTheDocument();
  });

  it("links review provenance inside spine detail disclosure", () => {
    render(
      <RunDetailFirstReviewSpineBand
        runId="run-abc"
        architectureId="architecture-identity-001"
        summary={baseSummary({})}
      />,
    );

    fireEvent.click(screen.getByText("Spine detail (counts, dispositions, policy, provenance)"));

    expect(screen.getByTestId("run-detail-first-review-spine-provenance-link")).toHaveAttribute(
      "href",
      "/architecture/architectures/architecture-identity-001/reviews/run-abc/provenance",
    );
  });

  it("withholds open gate links when review navigation input is missing", () => {
    render(
      <RunDetailFirstReviewSpineBand
        runId="run-abc"
        summary={baseSummary({
          openGateLabel: "Uncited finding",
          openGateNextAction: "Review the finding citation and record its disposition.",
          openGateReviewTab: "findings",
        })}
      />,
    );

    expect(screen.getByTestId("review-open-gate")).toHaveTextContent(
      "Open gate link withheld until review context is available.",
    );
    expect(screen.queryByRole("link", { name: "Open the gate" })).not.toBeInTheDocument();
  });
});
