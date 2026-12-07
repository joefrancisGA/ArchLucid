import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { RunDetailPageViewCreateHome } from "./RunDetailPageViewCreateHome";
import type { RunDetailPageModel } from "./run-detail-page-model";
import type { RunDetailPresentation } from "./run-detail-page-presentation";

vi.mock("./run-detail-page-view-deferred-chunks", () => ({
  RunDetailActivitySourcesPanelDeferred: () => null,
  RunDetailArchitectureCreateWorkItemSectionDeferred: () => null,
  RunDetailArchitectureCreatedWorkspaceDeferred: (props: {
    readonly scopedEvidenceContradictionReviews?: readonly { findingId: string }[];
    readonly evidenceGraphSnapshotId?: string | null;
  }) => (
    <div
      data-testid="create-home-architecture-workspace-stub"
      data-scoped-contradiction-count={props.scopedEvidenceContradictionReviews?.length ?? 0}
      data-evidence-graph-snapshot-id={props.evidenceGraphSnapshotId ?? ""}
    />
  ),
  RunDetailArchitectureSponsorSharingPanelDeferred: () => null,
  RunDetailCreateHomeActivityPanelDeferred: () => null,
  RunDetailCreateHomeEvidencePanelDeferred: () => null,
  RunDetailGovernanceDecisionSectionDeferred: () => null,
  RunDetailReviewPackageDoThisNextResolvedDeferred: () => null,
  RunDetailSubmittedArchitectureSectionDeferred: () => null,
}));

vi.mock("./RunDetailMidDeferredSections", () => ({ RunDetailMidDeferredSections: () => null }));
vi.mock("./RunDetailExplanationDeferred", () => ({ RunDetailExplanationDeferred: () => null }));
vi.mock("./RunDetailCreateHomeFindingsPanel", () => ({ RunDetailCreateHomeFindingsPanel: () => null }));
vi.mock("./RunDetailWorkspaceShell", () => ({ RunDetailWorkspaceDisclosureControls: () => null }));

const contradictionJson = JSON.stringify({
  schemaVersion: 1,
  observations: [
    { value: "true", source: "capture-a", evidenceReference: "receipt-a", provenance: "ObservedFact" },
    { value: "false", source: "capture-b", evidenceReference: "receipt-b", provenance: "ObservedFact" },
  ],
  nextStep: "Compare receipts.",
});

const basePresentation = {
  architectureCreatedBaseline: null,
  architectureCreatedHomeModel: null,
  architectureEditHref: null,
  blockingApprovalCount: 0,
  commitBlockedReason: null,
  createHomeActivityProvenanceAsOfLabel: null,
  createHomeActivityStatusLine: null,
  createHomeAnalysisStagesComplete: false,
  createHomePreFinalizeReadyToFinalize: false,
  deferredContext: null,
  evidenceCoverageSummary: { linkedCount: 0, totalCount: 0 },
  evidenceInventoryItems: [],
  findingsCiteEvidenceWithoutSourceNames: false,
  hasFindingsSnapshot: true,
  evidenceReviewDateLabel: null,
  findingCoverageSummary: null,
  findingsTriageVisibleCount: 0,
  finalizeReadinessEnabled: false,
  finalizeReadinessBlocks: [],
  quickDecisionFindings: [],
  requestAssumptionTexts: [],
  reviewDisplayTitle: "Review",
  reviewStatusSummary: { nextAction: "continue" },
  submittedArchitectureText: null,
} as unknown as RunDetailPresentation;

const graphSnapshotId = "44444444-4444-4444-4444-444444444444";

function createHomeModel(): RunDetailPageModel {
  return {
    resolvedDetail: {
      run: { runId: "run-create-home", graphSnapshotId },
      findingsSnapshot: {
        checklistCoverage: [
          {
            findingId: "chk-fnd115",
            findingType: "EvidenceContradiction",
            message: "Conflict",
            policyRuleId: "unresolved-evidence-contradiction",
            properties: {
              "evidenceContradiction.review.v1": contradictionJson,
            },
          },
        ],
      },
    },
    manifestId: null,
    buyerPolishedArtifactTable: false,
    showProgressTracker: false,
    artifacts: [],
  } as unknown as RunDetailPageModel;
}

describe("RunDetailPageViewCreateHome scoped FND-115 contradiction", () => {
  it("passes scoped contradiction reviews into architecture-created workspace", () => {
    render(
      <RunDetailPageViewCreateHome
        model={createHomeModel()}
        presentation={basePresentation}
        createHomeActivityOutcomeCardsEl={<h1>Governance</h1>}
        reviewPackageDoThisNextEvidenceProps={{
          evidenceCoverageLinkedCount: 0,
          evidenceCoverageTotalCount: 0,
          governanceDecisionRecorded: false,
          pipelineDiagnosticContext: null,
          lastFailureSummary: null,
          pipelineSummary: { runId: "run-create-home", description: "d" } as never,
          runCompletedUtc: null,
          intakeDescription: null,
          intakeSystemName: null,
          realModeFellBackToSimulator: false,
        }}
      />,
    );

    expect(screen.getByTestId("create-home-architecture-workspace-stub")).toHaveAttribute(
      "data-scoped-contradiction-count",
      "1",
    );
    expect(screen.getByTestId("create-home-architecture-workspace-stub")).toHaveAttribute(
      "data-evidence-graph-snapshot-id",
      graphSnapshotId,
    );
  });
});