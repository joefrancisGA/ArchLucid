import { render, screen } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

const evalChromeShellState = vi.hoisted(() => ({ current: false }));
const workingModeState = vi.hoisted(() => ({ current: false }));

vi.mock("@/hooks/useProductionDeskChrome", () => ({
  useProductionEvalChrome: () => evalChromeShellState.current,
}));

vi.mock("next/navigation", () => ({
  usePathname: () => "/",
  useRouter: () => ({ replace: vi.fn(), push: vi.fn() }),
  useSearchParams: () => new URLSearchParams(),
}));

vi.mock("@/components/WorkspaceModeProvider", () => ({
  useWorkspaceMode: () => ({
    mode: workingModeState.current ? "working" : "guided",
    isWorkingMode: workingModeState.current,
    setAndPersist: vi.fn(),
  }),
}));

// Product imports next/dynamic wrappers from deferred-chunks (TB-2145); leaf mocks alone never render.
vi.mock("./operator-home-page-view-deferred-chunks", () => ({
  PilotCommandCenterCardDeferred: () => <div data-testid="home-block-pilot-command-center" />,
  OperatorHomeSponsorRoiStripDeferred: () => <div data-testid="home-block-sponsor-roi" />,
  OperatorHomeBelowFoldPanelsDeferred: (props: {
    readonly buyerPolishedShell?: boolean;
    readonly showFirstValueCallout?: boolean;
  }) => (
    <>
      <div data-testid="home-block-explore-sample" />
      {props.buyerPolishedShell === true ? null : (
        <>
          <div data-testid="home-block-workspace-context">
            <div data-testid="operator-home-workspace-metrics-summary" />
            <div data-testid="home-block-workspace-status" />
          </div>
          <div data-testid="home-block-advanced-guidance" />
        </>
      )}
    </>
  ),
  BuyerPolishedHomeHeroSectionDeferred: () => (
    <section data-testid="operator-home-hero-section">
      <div data-testid="home-block-pilot-command-center" />
    </section>
  ),
  OperatorHomeGateDeferred: ({ children }: { children: React.ReactNode }) => <>{children}</>,
  OperatorHomeStickinessCockpitDeferred: () => <div data-testid="operator-home-stickiness-cockpit" />,
  WorkspaceModeGuidedWorkingOfferHostDeferred: () => null,
}));

vi.mock("@/lib/demo-ui-env", async (importOriginal) => {
  const actual = await importOriginal<typeof import("@/lib/demo-ui-env")>();

  return {
    ...actual,
    isOperatorExperienceFullShellEnv: vi.fn(() => true),
  };
});

// Keep the real view under test, but stub shell chrome that pulls large client graphs (CI heap OOM on app-operator-e).
vi.mock("@/components/operator/OperatorPageContainer", () => ({
  OperatorPageContainer: ({ children }: { children: React.ReactNode }) => <div data-testid="operator-page-container">{children}</div>,
}));

vi.mock("@/components/operator-home/operator-home-workspace-activity-context", () => ({
  OperatorHomeWorkspaceActivityProvider: ({ children }: { children: React.ReactNode }) => <>{children}</>,
  useOperatorHomeWorkspaceActivity: () => ({
    hasReviews: false,
    hasOverviewReviewRows: false,
    openFindingsCount: 0,
  }),
}));

vi.mock("@/components/operator-home/OperatorHomeDeferredPanels", () => ({
  OperatorHomeDeltaPanel: () => <div data-testid="home-block-delta-panel" />,
  OperatorHomeRunsPanel: () => <div data-testid="home-block-runs-dashboard" />,
  OperatorHomeWorkspaceStatusPanel: () => <div data-testid="home-block-workspace-status" />,
}));

vi.mock("@/components/operator-home/UnfinishedWorkRail", () => ({
  UnfinishedWorkRail: () => null,
}));

vi.mock("@/components/operator-home/OperatorHomeRecommendedNextCard", () => ({
  OperatorHomeRecommendedNextCard: () => <div data-testid="operator-home-recommended-next-card" />,
}));

vi.mock("@/components/operator-home/OperatorHomeWorkspaceMetricsStrip", () => ({
  OperatorHomeWorkspaceMetricsStrip: () => <div data-testid="operator-home-workspace-metrics-strip" />,
}));

vi.mock("@/components/operator-home/OperatorHomeCompactStartingActionsSection", () => ({
  OperatorHomeCompactStartingActionsSection: () => <div data-testid="operator-home-start-something" />,
}));

vi.mock("@/components/operator/OperatorAttentionKindStrip", () => ({
  OperatorAttentionKindStrip: () => <div data-testid="operator-attention-kind-strip" />,
}));

vi.mock("@/components/operator-home/OperatorHomeDeferredOnboarding", () => ({
  OperatorHomeDeferredOnboarding: () => null,
  OperatorHomeFirstValueCallout: () => null,
}));

vi.mock("@/components/usability/PageContextualHelpButton", () => ({
  PageContextualHelpButton: () => <div data-testid="page-contextual-help-button">Help</div>,
  PAGE_HELP_SHORT_TRIGGER_TEXT: "Help",
}));

import { OperatorHomePageView } from "./OperatorHomePageView";
import { OPERATOR_HOME_SECTION_HEADING } from "@/lib/design-tokens";
import { OPERATOR_HOME_RECENT_REVIEWS_HEADING } from "@/lib/operator/operator-home-recent-reviews-heading";
import {
  OPERATOR_HOME_WORKING_EMPTY_PAGE_SUBTITLE,
  OPERATOR_HOME_WORKING_PAGE_SUBTITLE,
} from "@/lib/operator/operator-home-page-copy";
import { OPERATOR_HOME_BUYER_ORIENTATION_PARAGRAPH } from "./operator-home-page-surface-copy";
import type { OperatorHomePageViewModel } from "./operator-home-page-view-model";

const mockRunsDashboard: OperatorHomePageViewModel["runsDashboard"] = {
  projectId: "default",
  page: 1,
  pageSize: 5,
  items: [],
  totalCount: 0,
  loadFailure: null,
  malformedMessage: null,
  usedStaticRunsFallback: false,
  buyerPolishedShell: false,
};

const sampleRun = {
  runId: "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
  projectId: "default",
  createdUtc: "2026-01-01T00:00:00Z",
  description: "Active review",
  hasFindingsSnapshot: false,
  hasGoldenManifest: false,
} as const;

function mockHomeModel(buyerPolishedShell: boolean): OperatorHomePageViewModel {
  evalChromeShellState.current = buyerPolishedShell;

  return {
    buyerPolishedShell,
    runsDashboard: {
      ...mockRunsDashboard,
      buyerPolishedShell,
      items: [sampleRun],
      totalCount: 1,
    },
  };
}

describe("OperatorHomePageView", () => {
  beforeEach(() => {
    workingModeState.current = false;
    evalChromeShellState.current = false;
  });

  it("uses start language on empty working Home instead of resume", () => {
    workingModeState.current = true;
    evalChromeShellState.current = false;

    render(
      <OperatorHomePageView
        model={{
          buyerPolishedShell: false,
          runsDashboard: {
            ...mockRunsDashboard,
            items: [],
            totalCount: 0,
          },
        }}
      />,
    );

    const subtitle = screen.getByTestId("operator-home-page-subtitle");

    expect(subtitle).toHaveTextContent(OPERATOR_HOME_WORKING_EMPTY_PAGE_SUBTITLE);
    expect(subtitle).not.toHaveTextContent("Resume");
    expect(screen.getByText(OPERATOR_HOME_BUYER_ORIENTATION_PARAGRAPH)).toBeInTheDocument();
    expect(OPERATOR_HOME_BUYER_ORIENTATION_PARAGRAPH.toLowerCase()).not.toContain("resume");
  });

  it("uses resume language on working Home when reviews are already in progress", () => {
    workingModeState.current = true;
    evalChromeShellState.current = false;

    render(<OperatorHomePageView model={mockHomeModel(false)} />);

    const subtitle = screen.getByTestId("operator-home-page-subtitle");

    expect(subtitle).toHaveTextContent(OPERATOR_HOME_WORKING_PAGE_SUBTITLE);
    expect(subtitle).toHaveTextContent("1 active review");
  });

  it("mounts Home header chrome with PageContextualHelp (HOM / TB-1667)", () => {
    render(<OperatorHomePageView model={mockHomeModel(false)} />);

    expect(screen.getByTestId("operator-home-page-title")).toBeInTheDocument();
    expect(screen.getByTestId("page-contextual-help-button")).toBeInTheDocument();
    expect(screen.getByTestId("operator-home-refresh-button")).toBeInTheDocument();
  });

  it("mounts Home header chrome on buyer-polished home (HOM / TB-1667)", () => {
    render(<OperatorHomePageView model={mockHomeModel(true)} />);

    expect(screen.getByTestId("operator-home-page-title")).toBeInTheDocument();
    expect(screen.getByTestId("page-contextual-help-button")).toBeInTheDocument();
    expect(screen.queryByTestId("operator-home-scope-details")).toBeNull(); // TB-2093
  });

  it("renders Recent reviews as a secondary section heading in buyer-polished home (TB-347)", () => {
    render(<OperatorHomePageView model={mockHomeModel(true)} />);

    const heading = screen.getByRole("heading", { level: 2, name: OPERATOR_HOME_RECENT_REVIEWS_HEADING });

    expect(heading).toHaveAttribute("id", "operator-home-reviews-heading");
    expect(heading.className).toContain("font-semibold");
    expect(OPERATOR_HOME_SECTION_HEADING).toContain("font-semibold");
    expect(heading.className).not.toContain("font-bold");
  });

  it("renders the same Recent reviews heading in full operator home (TB-347)", () => {
    render(<OperatorHomePageView model={mockHomeModel(false)} />);

    expect(screen.getByRole("heading", { level: 2, name: OPERATOR_HOME_RECENT_REVIEWS_HEADING })).toBeInTheDocument();
  });

  it("orders populated buyer-polished home as recent reviews, then explore sample without advanced guidance", () => {
    render(<OperatorHomePageView model={mockHomeModel(true)} />);

    expect(screen.queryByTestId("operator-home-orientation-top")).toBeNull();
    expect(screen.queryByTestId("operator-home-hero-section")).toBeNull();
    expect(screen.getByTestId("home-block-runs-dashboard")).toBeInTheDocument();
    expect(screen.getByTestId("home-block-explore-sample")).toBeInTheDocument();
    expect(screen.queryByTestId("home-block-advanced-guidance")).toBeNull();
    expect(screen.queryByTestId("home-block-workspace-status")).toBeNull();
    expect(screen.queryByTestId("home-block-example-request")).toBeNull();

    const runsDashboard = screen.getByTestId("home-block-runs-dashboard");
    const exploreSample = screen.getByTestId("home-block-explore-sample");

    expect(runsDashboard.compareDocumentPosition(exploreSample) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy();
  });

  it("keeps operator shell workspace activity, explore sample, workspace context, and advanced guidance in order", () => {
    render(<OperatorHomePageView model={mockHomeModel(false)} />);

    expect(screen.queryByTestId("home-block-pilot-command-center")).toBeNull();
    expect(screen.getByTestId("home-block-runs-dashboard")).toBeInTheDocument();
    expect(screen.getByTestId("home-block-explore-sample")).toBeInTheDocument();
    expect(screen.getByTestId("home-block-workspace-context")).toBeInTheDocument();
    expect(screen.getByTestId("home-block-workspace-status")).toBeInTheDocument();
    expect(screen.getByTestId("home-block-advanced-guidance")).toBeInTheDocument();
    expect(screen.queryByTestId("home-block-example-request")).toBeNull();

    const runsDashboard = screen.getByTestId("home-block-runs-dashboard");
    const exploreSample = screen.getByTestId("home-block-explore-sample");
    const workspaceContext = screen.getByTestId("home-block-workspace-context");
    const advancedGuidance = screen.getByTestId("home-block-advanced-guidance");

    expect(runsDashboard.compareDocumentPosition(exploreSample) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy();
    expect(exploreSample.compareDocumentPosition(workspaceContext) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy();
    expect(workspaceContext.compareDocumentPosition(advancedGuidance) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy();
  });

  it.each([false, true])(
    "does not mount the stickiness cockpit on returning home (buyerPolishedShell=%s)",
    (buyerPolishedShell) => {
      evalChromeShellState.current = buyerPolishedShell;

      render(
        <OperatorHomePageView
          model={{
            buyerPolishedShell,
            runsDashboard: {
              ...mockRunsDashboard,
              buyerPolishedShell,
              items: [
                {
                  runId: "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
                  projectId: "default",
                  createdUtc: "2026-01-01T00:00:00Z",
                  hasGoldenManifest: true,
                },
              ],
              totalCount: 1,
            },
          }}
        />,
      );

      expect(screen.queryByTestId("operator-home-stickiness-cockpit")).not.toBeInTheDocument();
    },
  );


  it("shows the attention kind strip with helper copy on populated operator home (TB-2353)", () => {
    evalChromeShellState.current = false;

    render(
      <OperatorHomePageView
        model={{
          buyerPolishedShell: false,
          runsDashboard: {
            ...mockRunsDashboard,
            items: [sampleRun],
            totalCount: 1,
          },
        }}
      />,
    );

    expect(screen.getByTestId("operator-attention-kind-strip")).toBeInTheDocument();
  });
});
