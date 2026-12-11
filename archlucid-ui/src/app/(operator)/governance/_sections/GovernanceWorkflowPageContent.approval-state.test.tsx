import { render, screen, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { renderWithOperatorQuery } from "@/testing/render-with-operator-query";
import { useOperatorQueryTestLifecycle } from "@/testing/operator-query-test-helpers";
import {
  resetGovernanceWorkflowVitestNavigation,
  scopeGovernanceWorkflowVitestReview,
} from "@/testing/governance-workflow-vitest-navigation";

const governanceWorkflowVitestNavigation = vi.hoisted(() => ({
  searchParams: new URLSearchParams(),
}));

import type { GovernanceApprovalRequest } from "@/types/governance-workflow";
import { GOVERNANCE_WORKFLOW_OUTCOME_NO_REQUESTS } from "@/lib/governance/governance-workflow-section-copy";

const apiHoisted = vi.hoisted(() => ({
  listApprovalRequests: vi.fn(),
  listPromotions: vi.fn(),
  listActivations: vi.fn(),
  getGovernanceDashboard: vi.fn(),
  getGovernanceDecisionsNeededSummary: vi.fn(),
  listRunsByProjectPaged: vi.fn(),
  getRunSummary: vi.fn(),
  getRunDetail: vi.fn(),
}));

vi.mock("@/hooks/use-operate-capability", () => ({
  useOperateCapability: (): boolean => false,
}));

vi.mock("@/lib/demo-ui-env", async (importOriginal) => {
  const mod = await importOriginal<typeof import("@/lib/demo-ui-env")>();

  return {
    ...mod,
    isBuyerPolishedOperatorShellEnv: (): boolean => false,
  };
});

vi.mock("@/hooks/useProductionDeskChrome", () => ({
  useProductionDeskChrome: () => false,
  useProductionEvalChrome: () => true,
}));

vi.mock("@/lib/operator/operator-static-demo", async (importOriginal) => {
  const mod = await importOriginal<typeof import("@/lib/operator/operator-static-demo")>();

  return {
    ...mod,
    isStaticDemoPayloadFallbackEnabled: (): boolean => false,
    shouldSeedStaticDemoGovernanceRecordsForRun: (): boolean => false,
  };
});

vi.mock("next/navigation", () => ({
  usePathname: (): string => "/governance/approval-queue",
  useRouter: (): { push: () => void; replace: () => void } => ({ push: vi.fn(), replace: vi.fn() }),
  useSearchParams: (): URLSearchParams => governanceWorkflowVitestNavigation.searchParams,
}));

vi.mock("@/lib/api", async (importOriginal) => {
  const mod = await importOriginal<typeof import("@/lib/api")>();

  return {
    ...mod,
    listApprovalRequests: apiHoisted.listApprovalRequests,
    listPromotions: apiHoisted.listPromotions,
    listActivations: apiHoisted.listActivations,
    getGovernanceDashboard: apiHoisted.getGovernanceDashboard,
    getGovernanceDecisionsNeededSummary: apiHoisted.getGovernanceDecisionsNeededSummary,
    listRunsByProjectPaged: apiHoisted.listRunsByProjectPaged,
    getRunSummary: apiHoisted.getRunSummary,
    getRunDetail: apiHoisted.getRunDetail,
  };
});

vi.mock("@/lib/api/policy-governance-api", async (importOriginal) => {
  const mod = await importOriginal<typeof import("@/lib/api/policy-governance-api")>();

  return {
    ...mod,
    listApprovalRequests: apiHoisted.listApprovalRequests,
    listPromotions: apiHoisted.listPromotions,
    listActivations: apiHoisted.listActivations,
    getGovernanceDashboard: apiHoisted.getGovernanceDashboard,
    fetchGovernanceEnvironmentCatalog: vi.fn().mockResolvedValue({
      isAdministratorConfigured: false,
      environments: [],
    }),
  };
});

vi.mock("@/lib/api/governance-stickiness-api", async (importOriginal) => {
  const mod = await importOriginal<typeof import("@/lib/api/governance-stickiness-api")>();

  return {
    ...mod,
    getGovernanceDecisionsNeededSummary: apiHoisted.getGovernanceDecisionsNeededSummary,
  };
});

vi.mock("@/lib/query/operator-query-persist-client", () => ({
  setupOperatorQueryClientPersistence: () => {},
}));

vi.mock("next/link", () => ({
  default: ({
    href,
    children,
    ...rest
  }: {
    href: string;
    children: React.ReactNode;
    [key: string]: unknown;
  }) => (
    <a href={typeof href === "string" ? href : "#"} {...rest}>
      {children}
    </a>
  ),
}));

vi.mock("./governance-workflow-deferred-chunks", async () => {
  const contextBar = await import("./GovernanceReviewContextBar");
  const overview = await import("./GovernanceOverviewPanel");
  const submit = await import("./GovernanceWorkflowSubmitSection");
  const approvals = await import("./GovernanceWorkflowApprovalsList");
  const promotions = await import("./GovernanceWorkflowPromotionsActivationsSection");
  const dialogs = await import("./GovernanceWorkflowDialogs");
  const buyerStrip = await import("@/components/cto-demo/CtoDemoBuyerValueStrip");
  const segregation = await import("@/components/cto-demo/CtoDemoSegregationCallout");
  const previewHint = await import("@/components/OperateCapabilityHints");
  const quickstart = await import("@/components/governance/GovernanceInteractiveQuickstartContent");
  const storyCard = await import("@/components/governance/GovernanceApprovalStoryCard");
  const advancedOptions = await import("@/components/AdvancedOptionsAccordion");

  return {
    GovernanceOverviewPanelDeferred: overview.GovernanceOverviewPanel,
    GovernanceReviewContextBarDeferred: contextBar.GovernanceReviewContextBar,
    GovernanceWorkflowSubmitSectionDeferred: submit.GovernanceWorkflowSubmitSection,
    GovernanceWorkflowApprovalsListDeferred: approvals.GovernanceWorkflowApprovalsList,
    GovernanceWorkflowPromotionsActivationsSectionDeferred:
      promotions.GovernanceWorkflowPromotionsActivationsSection,
    GovernanceWorkflowDialogsDeferred: dialogs.GovernanceWorkflowDialogs,
    CtoDemoBuyerValueStripDeferred: buyerStrip.CtoDemoBuyerValueStrip,
    CtoDemoSegregationCalloutDeferred: segregation.CtoDemoSegregationCallout,
    CtoDemoGovernancePreviewHintDeferred: previewHint.CtoDemoGovernancePreviewHint,
    GovernanceInteractiveQuickstartContentDeferred: quickstart.GovernanceInteractiveQuickstartContent,
    GovernanceApprovalStoryCardDeferred: storyCard.GovernanceApprovalStoryCard,
    AdvancedOptionsAccordionDeferred: advancedOptions.AdvancedOptionsAccordion,
  };
});

import { GovernanceWorkflowPageContent } from "./GovernanceWorkflowPageContent";

const approvedRequest: GovernanceApprovalRequest = {
  approvalRequestId: "claims-intake-approval-001",
  runId: "gov-ui-shape-run",
  manifestVersion: "3.4.1",
  sourceEnvironment: "dev",
  targetEnvironment: "test",
  status: "Approved",
  requestedBy: "Taylor Morgan",
  reviewedBy: "Jordan Lee",
  requestComment: "Request approval for use of the finalized intake review after privacy review.",
  reviewComment: "Approved — maintain weekly monitoring on unstructured attachment volume.",
  requestedUtc: "2026-01-14T21:00:00.000Z",
  reviewedUtc: "2026-01-14T22:05:00.000Z",
};

describe("GovernanceWorkflowPageContent approval state", () => {
  useOperatorQueryTestLifecycle();

  beforeEach(() => {
    resetGovernanceWorkflowVitestNavigation(governanceWorkflowVitestNavigation);
    apiHoisted.listApprovalRequests.mockResolvedValue([]);
    apiHoisted.listPromotions.mockResolvedValue([]);
    apiHoisted.listActivations.mockResolvedValue([]);
    apiHoisted.getGovernanceDashboard.mockResolvedValue({
      pendingApprovals: [],
      recentDecisions: [],
      recentChanges: [],
      pendingCount: 0,
    });
    apiHoisted.getGovernanceDecisionsNeededSummary.mockResolvedValue({
      pendingApprovals: 0,
      staleRisks: 0,
      unownedHighSeverityRisks: 0,
      findingsAwaitingEvidence: 0,
      waiversExpiringWithin14Days: 0,
      deferredFindingsDue: 0,
      totalDecisionItems: 0,
    });
    apiHoisted.listRunsByProjectPaged.mockResolvedValue({
      items: [{ runId: "gov-ui-shape-run", projectId: "default", description: "UI shape fixture", createdUtc: "" }],
      totalCount: 1,
      page: 1,
      pageSize: 50,
      hasMore: false,
    });
    apiHoisted.getRunSummary.mockResolvedValue({
      runId: "gov-ui-shape-run",
      projectId: "default",
      createdUtc: "",
      displayName: "",
      description: "",
    });
    apiHoisted.getRunDetail.mockResolvedValue({ data: { run: { currentManifestVersion: "" } } });
  });

  it("renders the governance job router triad with Approval queue current (TB-2230)", async () => {
    scopeGovernanceWorkflowVitestReview(governanceWorkflowVitestNavigation, "gov-ui-shape-run");
    renderWithOperatorQuery(<GovernanceWorkflowPageContent />);

    const strip = await screen.findByTestId("governance-job-router");
    expect(strip).toHaveAttribute("data-current-job", "approve-governance");
    expect(screen.getByTestId("governance-job-router-option-approve-governance")).toHaveAttribute(
      "data-current",
      "true",
    );
    expect(screen.getByTestId("governance-job-router-option-triage-findings")).toHaveAttribute(
      "href",
      "/governance/findings",
    );
    expect(screen.getByTestId("governance-job-router-option-record-decisions")).toHaveAttribute(
      "href",
      "/governance/decision-register",
    );
  });

  it("shows no-request guidance without completion messaging when a review has no approval history", async () => {
    scopeGovernanceWorkflowVitestReview(governanceWorkflowVitestNavigation, "gov-ui-shape-run");
    renderWithOperatorQuery(<GovernanceWorkflowPageContent />);

    await waitFor(() => {
      expect(screen.getByTestId("governance-review-context-bar")).toBeInTheDocument();
    });

    expect(screen.getByText("No approval requests for this review")).toBeInTheDocument();
    const banner = screen.getByTestId("governance-workflow-outcome-banner");
    expect(banner).toHaveTextContent(GOVERNANCE_WORKFLOW_OUTCOME_NO_REQUESTS);
    expect(banner.className).not.toContain("max-w-prose");
    expect(screen.queryByTestId("governance-buyer-approval-record-lead")).not.toBeInTheDocument();
    expect(screen.queryByText(/approval path complete/i)).not.toBeInTheDocument();
  });

  it("shows supporting approval request history when an approved request exists", async () => {
    apiHoisted.listApprovalRequests.mockResolvedValue([approvedRequest]);
    scopeGovernanceWorkflowVitestReview(governanceWorkflowVitestNavigation, "gov-ui-shape-run");
    renderWithOperatorQuery(<GovernanceWorkflowPageContent />);

    await waitFor(() => {
      expect(screen.getByTestId("governance-approval-requests-section")).toBeInTheDocument();
      expect(screen.getByText(/Taylor Morgan/i)).toBeInTheDocument();
    });

    expect(screen.queryByText("No approval requests for this review")).not.toBeInTheDocument();
    expect(screen.queryByTestId("governance-workflow-outcome-banner")).not.toBeInTheDocument();
    expect(screen.getByText(/Taylor Morgan/i)).toBeInTheDocument();
    expect(screen.getByText(/Jordan Lee/i)).toBeInTheDocument();
    expect(screen.getByText(/claims-intake-approval-001/i)).toBeInTheDocument();
  });
});
