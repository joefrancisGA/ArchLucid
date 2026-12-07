import { render, screen } from "@testing-library/react";
import type { ReactNode } from "react";
import { afterEach, beforeAll, describe, expect, it, vi } from "vitest";

const evalChromeFixtureOn = vi.hoisted(() => ({ enabled: true }));

vi.mock("next/navigation", async (importOriginal) => {
  const actual = await importOriginal<typeof import("next/navigation")>();
  return {
    ...actual,
    usePathname: () => "/architecture/reviews",
    useRouter: () => ({ push: vi.fn(), replace: vi.fn(), refresh: vi.fn() }),
    useSearchParams: () => new URLSearchParams(),
  };
});

const workspaceModeMock = vi.hoisted(() => ({ isWorkingMode: false, mode: "guided" as const }));

vi.mock("@/components/WorkspaceModeProvider", async (importOriginal) => {
  const actual = await importOriginal<typeof import("@/components/WorkspaceModeProvider")>();

  return {
    ...actual,
    useWorkspaceMode: () => workspaceModeMock,
  };
});

import {
  BUYER_RUNS_LIST_MALFORMED_BODY,
  BUYER_RUNS_LIST_MALFORMED_HEADING,
} from "@/lib/buyer/buyer-polish-copy";
import {
  REVIEWS_HUB_HEADER_START_LABEL,
  REVIEWS_HUB_LIST_LOAD_FAILURE_TRY_NEXT,
  REVIEWS_HUB_LIST_NOT_FOUND_TRY_NEXT,
  REVIEWS_HUB_MEDIAN_DELTA_TITLE,
  REVIEWS_HUB_PAGE_SUBTITLE,
  REVIEWS_HUB_PAGE_TITLE,
  REVIEWS_HUB_PRIMARY_START_LABEL,
  REVIEWS_HUB_RECENT_EMPTY_TITLE,
  REVIEWS_HUB_REVIEW_CYCLE_DELTA_TITLE,
} from "./reviews-hub-copy";
import {
  REVIEWS_HUB_FIRST_VIEWPORT_ID,
  REVIEWS_HUB_SKIP_LINK_LABEL,
  REVIEWS_HUB_SKIP_TARGET_ID,
} from "@/lib/reviews-hub-page-copy";
import { REVIEWS_HUB_CLAIM_DISCIPLINE } from "@/lib/reviews-hub-evidence-copy";
import { RunsPageView } from "./RunsPageView";
import type { RunsPageModel } from "./runs-page-model";
import { isOperatorExperienceFullShellEnv } from "@/lib/demo-ui-env";

beforeAll(() => {
  globalThis.ResizeObserver = class {
    observe(): void {}

    unobserve(): void {}

    disconnect(): void {}
  } as unknown as typeof ResizeObserver;
});

vi.mock("next/link", () => ({
  default: ({
    href,
    children,
    ...rest
  }: {
    href: string;
    children: ReactNode;
    [key: string]: unknown;
  }) => (
    <a href={href} {...rest}>
      {children}
    </a>
  ),
}));

vi.mock("@/components/operator/OperatorPageContainer", () => ({
  OperatorPageContainer: ({ children }: { children: ReactNode }) => <div>{children}</div>,
}));

vi.mock("@/components/operator/OperatorPageHeader", () => ({
  OperatorPageHeader: ({
    title,
    subtitle,
    metadata,
    actions,
    claimDiscipline,
  }: {
    title: string;
    subtitle?: string;
    metadata?: ReactNode;
    actions?: ReactNode;
    navHref?: string;
    claimDiscipline?: string;
  }) => (
    <div>
      <h2>{title}</h2>
      <span data-testid="page-heading-icon" aria-hidden="true" />
      {subtitle ? <p data-testid="runs-page-subtitle">{subtitle}</p> : null}
      {claimDiscipline ? (
        <p data-testid="reviews-hub-claim-discipline">{claimDiscipline}</p>
      ) : null}
      {metadata ? <div data-testid="runs-page-metadata">{metadata}</div> : null}
      {actions ? <div data-testid="runs-page-header-actions">{actions}</div> : null}
    </div>
  ),
}));

vi.mock("@/hooks/use-architecture-draft-registry-entries", () => ({
  useArchitectureDraftRegistryEntries: () => [],
  useArchitectureDraftRegistryHydrated: () => true,
}));

vi.mock("@/hooks/use-operator-attention-summary", () => ({
  useOperatorAttentionSummary: () => ({
    summaries: [
      { partition: "unfinished-work", totalCount: 2 },
      { partition: "assigned-to-me", totalCount: 1 },
      { partition: "alerts", totalCount: 0 },
      { partition: "awaiting-approval", totalCount: 3 },
    ],
    surfaceCounts: {},
  }),
}));

vi.mock("@/hooks/use-attention-partition-previews", () => ({
  useAttentionPartitionPreviews: () => ({}),
}));

vi.mock("@/components/operator/OperatorWelcomeOnboarding", () => ({
  OperatorWelcomeOnboarding: () => null,
}));

vi.mock("@/components/runs/RunsListProofHeadline", () => ({
  RunsListProofHeadline: () => null,
}));

vi.mock("./reviews-hub-deferred-chunks", async () => {
  const { ReviewsHubReviewInventory } = await import("./ReviewsHubReviewInventory");
  const { REVIEWS_HUB_MEDIAN_DELTA_TITLE, REVIEWS_HUB_REVIEW_CYCLE_DELTA_TITLE } = await import(
    "./reviews-hub-copy",
  );

  function ReviewsHubDisclosuresClientDeferredStub(props: {
    readonly attentionSuppressKinds: readonly string[];
    readonly firstCommittedRunId: string | null;
  }) {
    const suppress = new Set(props.attentionSuppressKinds);

    return (
      <div data-testid="reviews-hub-guidance">
        <div data-testid="reviews-hub-more-ways" />
        <div data-testid="reviews-hub-analytics">
          <div data-testid="reviews-hub-median-delta">{REVIEWS_HUB_MEDIAN_DELTA_TITLE}</div>
          {props.firstCommittedRunId !== null ? (
            <div data-testid="reviews-hub-review-cycle-delta">{REVIEWS_HUB_REVIEW_CYCLE_DELTA_TITLE}</div>
          ) : null}
        </div>
        {!suppress.has("unfinished-work") ? (
          <div data-testid="operator-attention-kind-chip-unfinished-work" />
        ) : null}
        {!suppress.has("awaiting-approval") ? (
          <div data-testid="operator-attention-kind-chip-awaiting-approval" />
        ) : null}
        <div data-testid="operator-attention-kind-chip-assigned-to-me" />
      </div>
    );
  }

  return {
    OperatorWelcomeOnboardingDeferred: () => null,
    ReviewsHubBeforeAfterDeltaPanelDeferred: () => null,
    ReviewsHubExploreSamplesDeferred: () => null,
    ReviewsHubPackageIncludesDeferred: () => null,
    ReviewsHubDisclosuresClientDeferred: ReviewsHubDisclosuresClientDeferredStub,
    ReviewsHubResumeDraftsDeferred: () => null,
    ArchLucidSealedReviewBuyerPathAutoDeferred: () => null,
    ReviewsHubReviewInventoryDeferred: ReviewsHubReviewInventory,
    RunsIndexBeforeAfterPanelDeferred: () => null,
    RunsListAggregateErrorBoundaryDeferred: () => <div data-testid="runs-list-advanced" />,
    RunsListProofHeadlineDeferred: () => null,
    ReviewsHubContinueReviewStripDeferred: () => null,
    OperatorHomeWorkingOpenGateStripDeferred: () => null,
  };
});

vi.mock("@/components/operator/OperatorDemoStaticBanner", () => ({
  OperatorDemoStaticBanner: () => null,
}));

vi.mock("@/lib/demo-ui-env", async (importOriginal) => {
  const actual = await importOriginal<typeof import("@/lib/demo-ui-env")>();

  return {
    ...actual,
    isBuyerPolishedOperatorShellEnv: () => false,
    isBuyerSafeDemoMarketingChromeEnv: () => false,
    isOperatorExperienceFullShellEnv: vi.fn(() => false),
  };
});

vi.mock("@/hooks/useProductionDeskChrome", () => ({
  useProductionDeskChrome: () => false,
  useProductionEvalChrome: () => evalChromeFixtureOn.enabled,
}));

function baseModel(overrides: Partial<RunsPageModel> = {}): RunsPageModel {
  return {
    projectId: "default",
    page: 1,
    pageSize: 25,
    runs: [],
    totalCount: 0,
    loadFailure: null,
    malformedMessage: null,
    usedStaticRunsFallback: false,
    nextCursorForClient: null,
    projectTitle: "Project: default",
    firstCommittedRunId: null,
    welcomeOnboardingEligible: false,
    ...overrides,
  };
}

describe("RunsPageView page chrome", () => {
  it("renders synchronized title and hub subtitle without default project metadata", () => {
    render(<RunsPageView model={baseModel()} />);

    expect(screen.getByRole("link", { name: REVIEWS_HUB_SKIP_LINK_LABEL })).toHaveAttribute(
      "href",
      `#${REVIEWS_HUB_SKIP_TARGET_ID}`,
    );
    expect(screen.getByTestId(REVIEWS_HUB_FIRST_VIEWPORT_ID)).toBeInTheDocument();
    expect(screen.getByRole("heading", { level: 2, name: REVIEWS_HUB_PAGE_TITLE })).toBeInTheDocument();
    expect(screen.getByTestId("page-heading-icon")).toBeInTheDocument();
    expect(screen.getByTestId("runs-page-subtitle")).toHaveTextContent(REVIEWS_HUB_PAGE_SUBTITLE);
    expect(screen.getByTestId("reviews-hub-claim-discipline")).toHaveTextContent(REVIEWS_HUB_CLAIM_DISCIPLINE);
    expect(screen.queryByTestId("runs-page-project-label")).toBeNull();
  });

  it("shows project metadata when the workspace project is not the default scope", () => {
    render(
      <RunsPageView
        model={baseModel({
          projectId: "claims-intake",
          projectTitle: "Project: claims-intake",
        })}
      />,
    );

    expect(screen.getByTestId("runs-page-project-label")).toHaveTextContent("Project: claims-intake");
    expect(screen.getByTestId("runs-page-project-label").querySelector("strong")).toHaveTextContent("Project:");
  });

  it("leads with summary and empty inventory state on an empty hub", () => {
    render(<RunsPageView model={baseModel({ totalCount: 0 })} />);

    expect(screen.getByTestId("runs-page-header-actions")).toBeInTheDocument();
    expect(screen.getByTestId("runs-page-start-review")).toHaveAttribute("href", "/architecture/reviews/new");
    expect(screen.getByTestId("runs-page-start-review")).toHaveTextContent(REVIEWS_HUB_HEADER_START_LABEL);
    expect(screen.getByTestId("reviews-hub-summary-row")).toBeInTheDocument();
    expect(screen.getByTestId("reviews-hub-summary-empty-hint")).toBeInTheDocument();
    expect(screen.queryByTestId("reviews-hub-more-ways")).toBeNull();
    expect(screen.queryByTestId("reviews-hub-explore-samples")).toBeNull();
    expect(screen.queryByTestId("reviews-hub-package-includes")).toBeNull();
    expect(screen.getByTestId("reviews-hub-recent-empty")).toBeInTheDocument();
    expect(screen.getByText(REVIEWS_HUB_RECENT_EMPTY_TITLE)).toBeInTheDocument();
    expect(screen.getByRole("link", { name: REVIEWS_HUB_PRIMARY_START_LABEL })).toHaveAttribute(
      "href",
      "/architecture/reviews/new",
    );
    expect(screen.queryByRole("link", { name: "Create architecture" })).toBeNull();
    expect(screen.queryByTestId("runs-list-advanced")).toBeNull();
    expect(screen.queryByTestId("reviews-hub-resume-drafts")).toBeNull();
  });

  it("puts summary and inventory first and parks samples/includes under a disclosure when reviews exist", () => {
    render(
      <RunsPageView
        model={baseModel({
          totalCount: 1,
          runs: [
            {
              runId: "review-001",
              projectId: "default",
              createdUtc: "2026-01-15T12:00:00.000Z",
              hasFindingsSnapshot: true,
              findingCount: 2,
            } as RunsPageModel["runs"][number],
          ],
        })}
      />,
    );

    expect(screen.getByTestId("reviews-hub-summary-row")).toBeInTheDocument();
    expect(screen.getByTestId("reviews-hub-toolbar")).toBeInTheDocument();
    expect(screen.getByTestId("reviews-hub-packages-table")).toBeInTheDocument();
    expect(screen.getByTestId("reviews-hub-row-review-001")).toBeInTheDocument();
    expect(screen.queryByTestId("reviews-hub-recent-empty")).toBeNull();

    const firstViewport = screen.getByTestId(REVIEWS_HUB_FIRST_VIEWPORT_ID);
    const guidance = screen.getByTestId("reviews-hub-guidance");

    expect(
      firstViewport.compareDocumentPosition(guidance) & Node.DOCUMENT_POSITION_FOLLOWING,
    ).toBeTruthy();

    expect(screen.getByTestId("reviews-hub-more-ways")).toBeInTheDocument();
    expect(screen.getByTestId("reviews-hub-guidance")).toBeInTheDocument();
    expect(screen.getByTestId("reviews-hub-analytics")).toBeInTheDocument();
    expect(screen.getByTestId("reviews-hub-median-delta")).toBeInTheDocument();
    expect(screen.getByTestId("reviews-hub-median-delta")).not.toHaveAttribute("open");
    expect(screen.getByText(REVIEWS_HUB_MEDIAN_DELTA_TITLE)).toBeInTheDocument();
    expect(screen.queryByTestId("reviews-hub-review-cycle-delta")).toBeNull();
    expect(screen.queryByTestId("runs-list-advanced")).toBeNull();
  });

  it("parks review-cycle delta under a collapsed disclosure when a committed run exists", () => {
    render(
      <RunsPageView
        model={baseModel({
          totalCount: 1,
          firstCommittedRunId: "review-committed-001",
          runs: [
            {
              runId: "review-committed-001",
              projectId: "default",
              createdUtc: "2026-01-15T12:00:00.000Z",
              hasFindingsSnapshot: true,
              findingCount: 2,
            } as RunsPageModel["runs"][number],
          ],
        })}
      />,
    );

    expect(screen.getByTestId("reviews-hub-review-cycle-delta")).toBeInTheDocument();
    expect(screen.getByTestId("reviews-hub-review-cycle-delta")).not.toHaveAttribute("open");
    expect(screen.getByText(REVIEWS_HUB_REVIEW_CYCLE_DELTA_TITLE)).toBeInTheDocument();
  });

  it("promotes the paginated inventory when the hub exceeds one page in full-operator shell", () => {
    vi.mocked(isOperatorExperienceFullShellEnv).mockReturnValue(true);

    render(
      <RunsPageView
        model={baseModel({
          totalCount: 30,
          pageSize: 25,
          runs: Array.from({ length: 25 }, (_, index) => ({
            runId: `review-${index + 1}`,
            projectId: "default",
            createdUtc: "2026-01-15T12:00:00.000Z",
            hasFindingsSnapshot: true,
            findingCount: 2,
          })) as RunsPageModel["runs"],
        })}
      />,
    );

    expect(screen.getByTestId("reviews-hub-paginated-inventory")).toBeInTheDocument();
    expect(screen.getByTestId("runs-list-advanced")).toBeInTheDocument();

    vi.mocked(isOperatorExperienceFullShellEnv).mockReturnValue(false);
  });
});

describe("RunsPageView load failure", () => {
  it("avoids connection advice when the list API returns not found", () => {
    render(
      <RunsPageView
        model={baseModel({
          loadFailure: {
            message: "Resource not found",
            problem: { title: "Not Found", errorCode: "RESOURCE_NOT_FOUND", detail: "Missing" },
            correlationId: "corr-404",
            httpStatus: 404,
            retryAfterSeconds: null,
          },
        })}
      />,
    );

    expect(screen.getByRole("alert")).toHaveTextContent("Not found in this workspace");
    expect(screen.getByText(REVIEWS_HUB_LIST_NOT_FOUND_TRY_NEXT)).toBeInTheDocument();
    expect(screen.queryByText(/Check your connection/i)).not.toBeInTheDocument();
  });

  it("keeps connection advice for non-404 list load failures", () => {
    render(
      <RunsPageView
        model={baseModel({
          loadFailure: {
            message: "Upstream unreachable",
            problem: null,
            correlationId: "corr-502",
            httpStatus: 502,
            retryAfterSeconds: null,
          },
        })}
      />,
    );

    expect(screen.getByText(REVIEWS_HUB_LIST_LOAD_FAILURE_TRY_NEXT)).toBeInTheDocument();
  });
});

describe("RunsPageView malformed response", () => {
  const originalNodeEnv = process.env.NODE_ENV;

  afterEach(() => {
    process.env.NODE_ENV = originalNodeEnv;
  });

  it("shows buyer-safe copy in production when the reviews list response is malformed", () => {
    process.env.NODE_ENV = "production";

    render(
      <RunsPageView
        model={baseModel({
          malformedMessage: "Expected array at items[] but received object.",
        })}
      />,
    );

    expect(screen.getByText(BUYER_RUNS_LIST_MALFORMED_HEADING)).toBeInTheDocument();
    expect(screen.getByText(BUYER_RUNS_LIST_MALFORMED_BODY)).toBeInTheDocument();
    expect(screen.queryByText(/Expected array at items/)).not.toBeInTheDocument();
    expect(screen.queryByText(/expected paged review summary shape/i)).not.toBeInTheDocument();
    expect(screen.queryByTestId("reviews-hub-summary-row")).toBeNull();
  });

  it("shows developer diagnostics in development when the reviews list response is malformed", () => {
    process.env.NODE_ENV = "development";

    const diagnostic = "Expected array at items[] but received object.";

    render(
      <RunsPageView
        model={baseModel({
          malformedMessage: diagnostic,
        })}
      />,
    );

    expect(screen.getByText(diagnostic)).toBeInTheDocument();
    expect(screen.getByText(/expected paged review summary shape/i)).toBeInTheDocument();
  });

  it("renders Report problem on malformed reviews hub response (TB-786)", () => {
    process.env.NODE_ENV = "production";

    render(
      <RunsPageView
        model={baseModel({
          malformedMessage: "Expected array at items[] but received object.",
        })}
      />,
    );

    expect(screen.getByTestId("fatal-page-report-problem-row")).toBeInTheDocument();
    expect(screen.getByTestId("report-problem-trigger")).toBeInTheDocument();
    expect(screen.queryByTestId("reviews-hub-summary-row")).toBeNull();
  });

  it("does not render Report problem on benign empty reviews hub", () => {
    render(<RunsPageView model={baseModel({ totalCount: 0 })} />);

    expect(screen.queryByTestId("report-problem-trigger")).not.toBeInTheDocument();
  });
});

describe("RunsPageView hub attention suppress (HCP-02)", () => {
  it("suppresses unfinished-work chips when in-progress inventory is visible", () => {
    render(
      <RunsPageView
        model={baseModel({
          totalCount: 1,
          runs: [
            {
              runId: "review-in-flight",
              projectId: "default",
              createdUtc: "2026-01-15T12:00:00.000Z",
              hasFindingsSnapshot: true,
              findingCount: 2,
            } as RunsPageModel["runs"][number],
          ],
        })}
      />,
    );

    expect(screen.queryByTestId("operator-attention-kind-chip-unfinished-work")).not.toBeInTheDocument();
    expect(screen.getByTestId("operator-attention-kind-chip-assigned-to-me")).toBeInTheDocument();
  });

  it("suppresses awaiting-approval chips when the summary row links to the approval queue", () => {
    render(
      <RunsPageView
        model={baseModel({
          totalCount: 1,
          runs: [
            {
              runId: "review-finalized",
              projectId: "default",
              createdUtc: "2026-01-15T12:00:00.000Z",
              hasGoldenManifest: true,
              hasFindingsSnapshot: true,
              findingCount: 1,
            } as RunsPageModel["runs"][number],
          ],
        })}
      />,
    );

    expect(screen.queryByTestId("operator-attention-kind-chip-awaiting-approval")).not.toBeInTheDocument();
    expect(screen.getByTestId("operator-attention-kind-chip-unfinished-work")).toBeInTheDocument();
  });
});
