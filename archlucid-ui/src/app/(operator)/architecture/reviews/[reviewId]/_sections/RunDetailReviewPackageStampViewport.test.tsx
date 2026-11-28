import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

const workspaceModeMock = vi.hoisted(() => ({ isWorkingMode: true }));

vi.mock("@/components/WorkspaceModeProvider", () => ({
  useWorkspaceMode: () => ({
    mode: workspaceModeMock.isWorkingMode ? "working" : "guided",
    mounted: true,
    accountSyncState: "synced",
    isWorkingMode: workspaceModeMock.isWorkingMode,
    setAndPersist: vi.fn(),
  }),
  useWorkspaceModeOrDefault: () => (workspaceModeMock.isWorkingMode ? "working" : "guided"),
}));

vi.mock("@/hooks/use-effective-working-career-rehearsal-door", () => ({
  useEffectiveWorkingCareerRehearsalDoor: () => ({
    door: "career",
    effectiveDoor: "career",
    mounted: true,
  }),
}));

vi.mock("@/components/governance/GovernanceRecordCorrectionDialog", () => ({
  GovernanceRecordCorrectionDialog: () => null,
}));

import { RunDetailReviewPackageStampViewport } from "./RunDetailReviewPackageStampViewport";
import { PIXEL_DIAGRAM_NOT_VERIFIABLE_OPERATOR_LINE } from "@/lib/architecture-spine/read-pixel-diagram-not-verifiable-sources";

const feasibilityVerdict = {
  kind: "SoftInfeasible" as const,
  summary: "Skipped required intake questions block a defensible yes.",
  transparencyTrail: {
    asserted: [{ key: "businessOutcome", value: "Reduce triage time" }],
    inferred: [{ key: "latency", value: "Sub-second p95", confidence: "medium" }],
    skipped: [{ questionKey: "drRpo", tier: "Must" as const }],
  },
};

describe("RunDetailReviewPackageStampViewport (FD-05)", () => {
  it("shows receipt and transparency trail together on the sealed Working stamp", () => {
    workspaceModeMock.isWorkingMode = true;

    render(
      <RunDetailReviewPackageStampViewport
        hasGoldenManifest
        runId="run-1"
        enginesSucceeded={16}
        feasibilityVerdict={feasibilityVerdict}
        runCompleted
      />,
    );

    expect(screen.getByTestId("run-detail-review-package-stamp-viewport")).toBeInTheDocument();
    expect(screen.getByTestId("run-detail-review-package-procurement-evidence")).toBeInTheDocument();
    expect(screen.getByTestId("run-detail-review-package-package-detail-disclosure")).toBeInTheDocument();
    expect(screen.getByTestId("run-detail-stamp-measurement-denominator")).toHaveTextContent(
      /16 catalog engines were recorded/,
    );
    expect(screen.getByTestId("run-detail-stamp-decision-receipt-strip")).toBeInTheDocument();
    expect(screen.getByTestId("transparency-trail-panel")).toBeInTheDocument();
    expect(screen.getByText(/asserted \(1\)/i)).toBeInTheDocument();
    expect(screen.getByText(/inferred \(1\)/i)).toBeInTheDocument();
    expect(screen.getByText(/skipped must questions \(1\)/i)).toBeInTheDocument();
  });

  it("keeps the findings next-action link on the sealed stamp", () => {
    workspaceModeMock.isWorkingMode = true;

    render(
      <RunDetailReviewPackageStampViewport
        hasGoldenManifest
        hasFindingsSnapshot
        runId="run-1"
        feasibilityVerdict={feasibilityVerdict}
        runCompleted
        quickDecisionFindings={[
          {
            findingId: "finding-1",
            title: "Open decision-grade finding",
            recommendation: "Review and record a disposition.",
            severityValue: 3,
            findingOrder: 0,
            aiReasoning: {},
            isMuted: false,
            muteReason: null,
            enforcementTier: "blocking",
            classification: "DecisionGradeFinding",
          },
        ] as never}
      />,
    );

    expect(screen.queryByTestId("run-detail-first-review-spine-open-gate-primary")).not.toBeInTheDocument();
    expect(screen.getByTestId("run-detail-first-review-spine-record-disposition-primary")).toHaveAttribute(
      "href",
      "/architecture/reviews/run-1?reviewTab=findings&findingId=finding-1&workbenchFocus=findings#run-detail-first-review-spine-findings",
    );
  });

  it("routes disposition findings links through the nested desk when parentArchitectureId is set", () => {
    workspaceModeMock.isWorkingMode = true;

    render(
      <RunDetailReviewPackageStampViewport
        hasGoldenManifest
        runId="run-1"
        parentArchitectureId="architecture-identity-001"
        hasFindingsSnapshot
        feasibilityVerdict={feasibilityVerdict}
        runCompleted
        quickDecisionFindings={[
          {
            findingId: "finding-1",
            title: "Open decision-grade finding",
            recommendation: "Review and record a disposition.",
            severityValue: 3,
            findingOrder: 0,
            aiReasoning: {},
            isMuted: false,
            muteReason: null,
            enforcementTier: "blocking",
            classification: "DecisionGradeFinding",
          },
        ] as never}
      />,
    );

    expect(screen.queryByTestId("run-detail-first-review-spine-open-gate-primary")).not.toBeInTheDocument();
    expect(screen.getByTestId("run-detail-first-review-spine-record-disposition-primary")).toHaveAttribute(
      "href",
      "/architecture/architectures/architecture-identity-001/reviews/run-1?reviewTab=findings&findingId=finding-1&workbenchFocus=findings#run-detail-first-review-spine-findings",
    );
  });

  it("shows skipped actor engines on the measurement strip for IaC-only graphs", () => {
    workspaceModeMock.isWorkingMode = true;

    render(
      <RunDetailReviewPackageStampViewport
        hasGoldenManifest
        runId="run-1"
        enginesSucceeded={12}
        analysisStagesComplete
        graphSnapshot={{ nodes: [] }}
        feasibilityVerdict={feasibilityVerdict}
        runCompleted
      />,
    );

    expect(screen.getByTestId("run-detail-stamp-measurement-denominator")).toHaveTextContent(
      "external-exposure",
    );
    expect(screen.getByTestId("run-detail-stamp-measurement-denominator")).toHaveTextContent(
      "no Actor nodes",
    );
  });

  it("keeps the sealed Guided stamp to receipt only so Overview can own the trail", () => {
    workspaceModeMock.isWorkingMode = false;

    render(
      <RunDetailReviewPackageStampViewport
        hasGoldenManifest
        runId="run-1"
        feasibilityVerdict={feasibilityVerdict}
        runCompleted
      />,
    );

    expect(screen.getByTestId("run-detail-stamp-decision-receipt-strip")).toBeInTheDocument();
    expect(screen.queryByTestId("transparency-trail-panel")).toBeNull();
  });

  it("renders the pre-seal stamp band when a golden manifest is present but feasibility is still hydrating", () => {
    workspaceModeMock.isWorkingMode = true;

    render(
      <RunDetailReviewPackageStampViewport
        hasGoldenManifest
        runId="run-1"
        feasibilityVerdict={null}
        runCompleted
      />,
    );

    expect(screen.getByTestId("run-detail-review-package-stamp-viewport")).toBeInTheDocument();
    expect(screen.queryByTestId("run-detail-stamp-decision-receipt-strip")).toBeNull();
  });

  it("shows the pre-finalize trail and coverage strip before seal", () => {
    workspaceModeMock.isWorkingMode = true;

    render(
      <RunDetailReviewPackageStampViewport
        hasGoldenManifest={false}
        runId="run-1"
        feasibilityVerdict={feasibilityVerdict}
        runCompleted={false}
        analysisStagesComplete
        transparencyTrail={feasibilityVerdict.transparencyTrail}
      />,
    );

    expect(screen.getByTestId("transparency-trail-panel")).toBeInTheDocument();
    expect(screen.queryByTestId("run-detail-stamp-decision-receipt-strip")).toBeNull();
    expect(screen.getByTestId("transparency-trail-panel").tagName).toBe("SECTION");
  });

  it("suppresses finalize-policy and quality-gate strips on terminal pre-stage failure", () => {
    workspaceModeMock.isWorkingMode = true;

    render(
      <RunDetailReviewPackageStampViewport
        hasGoldenManifest={false}
        runId="run-1"
        feasibilityVerdict={feasibilityVerdict}
        runCompleted={false}
        pipelineTerminalFailure
      />,
    );

    expect(screen.queryByTestId("run-detail-pre-finalize-gate-honesty-strip")).toBeNull();
    expect(screen.queryByTestId("run-detail-quality-gate-mode-strip")).toBeNull();
  });

  it("shows pixel-only diagram honesty on the measurement strip (AS-005)", () => {
    workspaceModeMock.isWorkingMode = true;

    render(
      <RunDetailReviewPackageStampViewport
        hasGoldenManifest
        runId="run-1"
        enginesSucceeded={16}
        feasibilityVerdict={feasibilityVerdict}
        runCompleted
        pixelDiagramNotVerifiableSources={[
          {
            fileName: "topology.png",
            sourceMimeType: "image/png",
            evidenceItemId: null,
            pendingStoredFileMarker: "pending-stored-file:topology.png",
          },
        ]}
      />,
    );

    expect(screen.getByTestId("pixel-diagram-not-verifiable-list")).toHaveTextContent(
      PIXEL_DIAGRAM_NOT_VERIFIABLE_OPERATOR_LINE,
    );
  });
});
