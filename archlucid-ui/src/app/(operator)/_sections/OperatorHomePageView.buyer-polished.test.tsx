import { render, screen, within } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

const navCommittedReviewMock = vi.hoisted(() => vi.fn(() => false));

vi.mock("@/lib/demo-ui-env", async (importOriginal) => {
  const actual = await importOriginal<typeof import("@/lib/demo-ui-env")>();

  return {
    ...actual,
    isBuyerPolishedOperatorShellEnv: (): boolean => true,
  };
});

vi.mock("@/hooks/useProductionDeskChrome", () => ({
  useProductionDeskChrome: () => false,
  useProductionEvalChrome: () => true,
}));

vi.mock("@/components/operator/OperatorNavAuthorityProvider", () => ({
  useNavCommittedArchitectureReview: () => navCommittedReviewMock(),
}));

vi.mock("@/components/usability/PageContextualHelpButton", () => ({
  PageContextualHelpButton: () => <div data-testid="page-contextual-help-button" />,
  PAGE_HELP_SHORT_TRIGGER_TEXT: "Help",
}));

vi.mock("./operator-home-page-view-deferred-chunks", () => ({
  BuyerPolishedHomeHeroSectionDeferred: () => <div data-testid="operator-home-hero-section" />,
  DevTestingQuickSwitchPanelDeferred: () => null,
  OperatorHomeBelowFoldPanelsDeferred: () => <div data-testid="home-block-explore-sample" />,
  OperatorHomeSponsorRoiStripDeferred: () => null,
  OperatorHomeStickinessCockpitDeferred: () => <div data-testid="operator-home-stickiness-cockpit" />,
  OperatorHomeGateDeferred: ({ children }: { readonly children: React.ReactNode }) => <>{children}</>,
  PilotCommandCenterCardDeferred: () => null,
  WorkspaceModeGuidedWorkingOfferHostDeferred: () => null,
  OperatorHomeInFlightSectionDeferred: () => null,
  UnfinishedWorkRailDeferred: () => null,
}));

vi.mock("@/components/operator-home/OperatorHomeDeferredOnboarding", () => ({
  OperatorHomeDeferredOnboarding: () => null,
}));

vi.mock("@/components/operator-home/OperatorHomeDeferredPanels", () => ({
  OperatorHomeRunsPanel: () => <div data-testid="home-block-runs-dashboard" />,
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

vi.mock("@/lib/operator/operator-home-refresh-context", () => ({
  OperatorHomeRefreshProvider: ({ children }: { readonly children: React.ReactNode }) => <>{children}</>,
  useOperatorHomeRefresh: () => ({
    refreshing: false,
    lastRefreshedAt: new Date("2026-07-09T12:00:00.000Z"),
    requestRefresh: vi.fn(),
  }),
}));

import { OperatorHomePageView } from "./OperatorHomePageView";
import type { OperatorHomePageViewModel } from "./operator-home-page-view-model";
import {
  BUYER_OPERATOR_HOME_PAGE_SUBTITLE,
} from "@/lib/operator/operator-home-page-copy";
import {
  OPERATOR_HOME_BUYER_ORIENTATION_PARAGRAPH,
  OPERATOR_HOME_COMPLETED_ORIENTATION_PARAGRAPH,
  OPERATOR_HOME_HEADER_CLAIM_DISCIPLINE_TEST_ID,
  OPERATOR_HOME_FIRST_VIEWPORT_TEST_ID,
  OPERATOR_HOME_ORIENTATION_BOTTOM_TEST_ID,
  OPERATOR_HOME_PRIMARY_CONTENT_ID,
  OPERATOR_HOME_SKIP_LINK_LABEL,
  OPERATOR_HOME_SKIP_TARGET_ID,
} from "./operator-home-page-surface-copy";
import {
  OPERATOR_HOME_CLAIM_DISCIPLINE,
  OPERATOR_HOME_FOLLOW_UPS_TITLE,
  OPERATOR_HOME_ORIENTATION_SOURCES,
} from "@/lib/operator/operator-home-evidence-copy";
import { OPERATOR_TYPOGRAPHY } from "@/lib/design-tokens";
import { filterOrientationSourcesForJobContext } from "@/lib/evidence-orientation/job-context-orientation-sources-filter";
import { OPERATOR_HOME_CANONICAL_PATH } from "@/lib/operator/operator-home-evidence-copy";
import { filterWhereToGoNextFollowUpLinks } from "@/lib/evidence-orientation/where-to-go-next-follow-up-links";
import { formatHelpFollowUpLinkAccessibleName } from "@/lib/help/help-follow-up-link-label";
import { HELP_PAGE_LAYOUT } from "@/lib/help/help-page-layout";

function mockHomeModel(overrides?: Partial<OperatorHomePageViewModel["runsDashboard"]>): OperatorHomePageViewModel {
  return {
    buyerPolishedShell: true,
    runsDashboard: {
      projectId: "default",
      page: 1,
      pageSize: 5,
      items: [],
      totalCount: 0,
      loadFailure: null,
      malformedMessage: null,
      usedStaticRunsFallback: false,
      buyerPolishedShell: true,
      ...overrides,
    },
  };
}

describe("OperatorHomePageView buyer-polished shell (HOM)", () => {
  beforeEach(() => {
    navCommittedReviewMock.mockReturnValue(false);
  });

  it("renders skip link, intro lead, overview, workspace before follow-ups on first-run overview", () => {
    render(<OperatorHomePageView model={mockHomeModel()} />);

    expect(screen.getByRole("link", { name: OPERATOR_HOME_SKIP_LINK_LABEL })).toHaveAttribute(
      "href",
      `#${OPERATOR_HOME_SKIP_TARGET_ID}`,
    );
    expect(screen.getByTestId(OPERATOR_HOME_PRIMARY_CONTENT_ID)).toHaveAttribute(
      "id",
      OPERATOR_HOME_PRIMARY_CONTENT_ID,
    );
    expect(screen.getByTestId(OPERATOR_HOME_FIRST_VIEWPORT_TEST_ID)).toHaveAttribute(
      "id",
      OPERATOR_HOME_SKIP_TARGET_ID,
    );
    expect(screen.getByTestId(OPERATOR_HOME_HEADER_CLAIM_DISCIPLINE_TEST_ID)).toHaveTextContent(
      OPERATOR_HOME_CLAIM_DISCIPLINE.slice(0, 40),
    );
    expect(screen.queryByTestId("operator-home-orientation-top")).toBeNull();
    expect(screen.queryByTestId(OPERATOR_HOME_ORIENTATION_BOTTOM_TEST_ID)).toBeNull();
    expect(screen.queryByTestId("operator-home-page-subtitle")).not.toBeInTheDocument();
    expect(screen.queryByText(BUYER_OPERATOR_HOME_PAGE_SUBTITLE)).not.toBeInTheDocument();
    expect(screen.getByTestId("page-contextual-help-button")).toBeInTheDocument();

    const primaryContent = screen.getByTestId(OPERATOR_HOME_PRIMARY_CONTENT_ID);
    expect(primaryContent).toBeVisible();
    const firstViewport = screen.getByTestId(OPERATOR_HOME_FIRST_VIEWPORT_TEST_ID);
    const workspace = screen.getByTestId("operator-home-workspace");

    expect(primaryContent).toContainElement(firstViewport);
    const intro = screen.getByTestId("operator-home-intro");
    const claimDiscipline = screen.getByTestId(OPERATOR_HOME_HEADER_CLAIM_DISCIPLINE_TEST_ID);

    expect(intro).toHaveTextContent(OPERATOR_HOME_BUYER_ORIENTATION_PARAGRAPH);
    expect(intro.className).toContain(OPERATOR_TYPOGRAPHY.helper);
    expect(intro.className).not.toContain(HELP_PAGE_LAYOUT.readingBody);
    expect(claimDiscipline.className).toContain(OPERATOR_TYPOGRAPHY.helper);
    expect(screen.queryByTestId("operator-home-overview")).toBeNull();
    expect(primaryContent).toContainElement(workspace);
    expect(firstViewport).toContainElement(intro);
    expect(within(workspace).getByTestId("operator-home-hero-section")).toBeInTheDocument();

    expect(firstViewport.compareDocumentPosition(workspace) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy();
  });

  it("renders returning-home hierarchy with metrics before recent reviews and orientation follow-ups", () => {
    navCommittedReviewMock.mockReturnValue(true);

    render(
      <OperatorHomePageView
        model={mockHomeModel({
          items: [
            {
              runId: "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
              projectId: "default",
              createdUtc: "2026-01-01T00:00:00Z",
              hasGoldenManifest: true,
            },
          ],
          totalCount: 1,
        })}
      />,
    );

    const workspace = screen.getByTestId("operator-home-workspace");
    const orderedLandmarks = [
      "operator-home-workspace-metrics-strip",
      "operator-home-start-something",
      "home-block-runs-dashboard",
    ]
      .map((testId) => workspace.querySelector(`[data-testid="${testId}"]`))
      .filter((node): node is HTMLElement => node !== null)
      .map((node) => node.getAttribute("data-testid"));

    expect(orderedLandmarks).toEqual([
      "operator-home-workspace-metrics-strip",
      "operator-home-start-something",
      "home-block-runs-dashboard",
    ]);
    expect(within(workspace).queryByTestId("operator-home-hero-section")).toBeNull();
    expect(within(workspace).queryByTestId("operator-home-recommended-next-card")).toBeNull();
    expect(screen.getByTestId(OPERATOR_HOME_ORIENTATION_BOTTOM_TEST_ID)).toBeInTheDocument();
    expect(screen.getByRole("heading", { level: 2, name: OPERATOR_HOME_FOLLOW_UPS_TITLE })).toBeInTheDocument();

    const primaryContent = screen.getByTestId(OPERATOR_HOME_PRIMARY_CONTENT_ID);
    const firstViewport = screen.getByTestId(OPERATOR_HOME_FIRST_VIEWPORT_TEST_ID);
    const intro = screen.getByTestId("operator-home-intro");
    const orientationBottom = screen.getByTestId(OPERATOR_HOME_ORIENTATION_BOTTOM_TEST_ID);
    const sourcesSection = screen.getByTestId("operator-home-settings-sources");

    expect(intro).toHaveTextContent(OPERATOR_HOME_COMPLETED_ORIENTATION_PARAGRAPH);
    expect(intro).not.toHaveTextContent("resume");
    expect(intro).not.toHaveTextContent("in-progress");

    expect(primaryContent).toContainElement(orientationBottom);
    expect(orientationBottom).toContainElement(sourcesSection);
    expect(firstViewport.compareDocumentPosition(intro) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy();
    expect(intro.compareDocumentPosition(workspace) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy();
    expect(workspace.compareDocumentPosition(orientationBottom) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy();

    const expectedSources = filterOrientationSourcesForJobContext(
      filterWhereToGoNextFollowUpLinks(OPERATOR_HOME_ORIENTATION_SOURCES),
      OPERATOR_HOME_CANONICAL_PATH,
    );

    for (const source of expectedSources) {
      const accessibleName = formatHelpFollowUpLinkAccessibleName(source.href, source.label);
      expect(within(sourcesSection).getByRole("link", { name: accessibleName })).toHaveAttribute("href", source.href);
    }
  });
});

vi.mock("@/components/WorkspaceModeProvider", async (importOriginal) => {
  const actual = await importOriginal<typeof import("@/components/WorkspaceModeProvider")>();
  const guidedWorkspace = {
    mode: "guided" as const,
    mounted: true,
    accountSyncState: "synced" as const,
    isWorkingMode: false,
    setAndPersist: vi.fn(),
  };

  return {
    ...actual,
    useWorkspaceMode: () => guidedWorkspace,
    useWorkspaceModeOrDefault: () => guidedWorkspace,
  };
});


