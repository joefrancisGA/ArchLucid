import { render, screen, waitFor } from "@testing-library/react";
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import {
  buyerPolishedShellVitestOverride,
  extendBuyerPolishedShellVitestMock,
} from "@/testing/buyer-polished-shell-vitest-override";
import { EXECUTION_MODE_ROI_PERIOD_MIX_FOOTNOTE } from "@/lib/execution-mode-honesty";

vi.mock("@/lib/demo-ui-env", async (importOriginal) =>
  extendBuyerPolishedShellVitestMock(importOriginal),
);

const navigation = vi.hoisted(() => ({ query: "" }));

vi.mock("next/navigation", () => ({
  usePathname: () => "/architecture/sponsor-dashboard",
  useSearchParams: () => new URLSearchParams(navigation.query),
  useRouter: () => ({
    push: vi.fn(),
    replace: vi.fn(),
    refresh: vi.fn(),
    back: vi.fn(),
    forward: vi.fn(),
    prefetch: vi.fn(),
  }),
}));

const sponsorRoiHistoryQueryMock = vi.hoisted(() => ({
  data: [
    {
      snapshotUtc: "2026-04-15T00:00:00Z",
      totalEstimatedUsdSavings: 500,
      criticalSecurityFindings: 2,
      realRunCount: 3,
      simulatorRunCount: 2,
      realModeSavingsUsd: 300,
      isMixedMode: true,
    },
    {
      snapshotUtc: "2026-05-15T00:00:00Z",
      totalEstimatedUsdSavings: 100,
      criticalSecurityFindings: 0,
      realRunCount: 0,
      simulatorRunCount: 4,
      realModeSavingsUsd: 0,
      isMixedMode: false,
    },
  ],
  isPending: false,
  isError: false,
  isFetching: false,
  refetch: vi.fn(),
}));

vi.mock("@/hooks/use-sponsor-roi-summary-history-query", () => ({
  useSponsorRoiSummaryHistoryQuery: () => sponsorRoiHistoryQueryMock,
}));

import { SponsorRoiTrendSection } from "./SponsorRoiTrendSection";

function renderWithQueryClient(ui: React.ReactElement) {
  const queryClient = new QueryClient({
    defaultOptions: {
      queries: {
        retry: false,
      },
    },
  });

  return render(<QueryClientProvider client={queryClient}>{ui}</QueryClientProvider>);
}

describe("SponsorRoiTrendSection", () => {
  beforeEach(() => {
    navigation.query = "";
    buyerPolishedShellVitestOverride.value = false;
    sponsorRoiHistoryQueryMock.isPending = false;
    sponsorRoiHistoryQueryMock.isError = false;
    sponsorRoiHistoryQueryMock.data = [
      {
        snapshotUtc: "2026-04-15T00:00:00Z",
        totalEstimatedUsdSavings: 500,
        criticalSecurityFindings: 2,
        realRunCount: 3,
        simulatorRunCount: 2,
        realModeSavingsUsd: 300,
        isMixedMode: true,
      },
      {
        snapshotUtc: "2026-05-15T00:00:00Z",
        totalEstimatedUsdSavings: 100,
        criticalSecurityFindings: 0,
        realRunCount: 0,
        simulatorRunCount: 4,
        realModeSavingsUsd: 0,
        isMixedMode: false,
      },
    ];
  });

  afterEach(() => {
    buyerPolishedShellVitestOverride.value = null;
  });

  it("uses buyer-safe ROI trend copy without endpoint names when buyer polish is off (TB-1533)", async () => {
    renderWithQueryClient(<SponsorRoiTrendSection defaultTimeRange="all" showTimeRangeSelector />);

    await waitFor(() => {
      expect(screen.getByTestId("exec-roi-trend-chart")).toBeInTheDocument();
    });

    expect(screen.queryByText(/GET \/v1\/roi\/sponsor-report\/history/i)).not.toBeInTheDocument();
    expect(screen.getByTestId("exec-roi-trend-range-quarter")).toBeInTheDocument();
  });

  it("shows mixed-mode footnote and simulator-only badge when history includes both modes", async () => {
    renderWithQueryClient(<SponsorRoiTrendSection defaultTimeRange="all" />);

    await waitFor(() => {
      expect(screen.getByTestId("exec-roi-trend-chart")).toBeInTheDocument();
    });

    expect(screen.getByTestId("exec-roi-trend-mixed-mode-footnote")).toHaveTextContent(
      EXECUTION_MODE_ROI_PERIOD_MIX_FOOTNOTE,
    );
    expect(screen.getByTestId("exec-roi-trend-simulator-only")).toHaveTextContent("Simulator runs only");
    expect(screen.getByTestId("exec-roi-trend-svg-chart")).toBeInTheDocument();
  });

  it("uses design-system time-range control and loading skeleton (TB-1536, TB-1532)", () => {
    sponsorRoiHistoryQueryMock.isPending = true;
    sponsorRoiHistoryQueryMock.data = undefined;

    renderWithQueryClient(<SponsorRoiTrendSection defaultTimeRange="all" showTimeRangeSelector />);

    expect(screen.getByTestId("exec-roi-trend-range-quarter")).toBeInTheDocument();
    expect(screen.getByTestId("exec-roi-trend-loading-skeleton")).toBeInTheDocument();
    expect(screen.getByText("Loading ROI trend…")).toHaveClass("sr-only");
  });

  it("uses Real-mode savings only on buyer-polished trend chart", async () => {
    buyerPolishedShellVitestOverride.value = true;

    renderWithQueryClient(<SponsorRoiTrendSection defaultTimeRange="all" />);

    await waitFor(() => {
      expect(screen.getByTestId("exec-roi-trend-chart")).toBeInTheDocument();
    });

    const bars = screen.getAllByTestId("exec-roi-trend-svg-bar");

    expect(bars).toHaveLength(2);
    expect(bars[0]?.parentElement?.querySelector("title")).toHaveTextContent("$300");
    expect(bars[1]?.parentElement?.querySelector("title")).toHaveTextContent("$0");
    expect(screen.getByTestId("exec-roi-trend-simulator-only")).toHaveTextContent("Rule-based analysis only");
    expect(screen.queryByTestId("exec-roi-trend-mixed-mode-footnote")).not.toBeInTheDocument();
  });
  it("returns to the default range when navigation drops the range parameter", () => {
    navigation.query = "range=year";
    const view = render(<SponsorRoiTrendSection defaultTimeRange="quarter" showTimeRangeSelector />);
    expect(screen.getByTestId("exec-roi-trend-range-year")).toHaveAttribute("aria-current", "page");

    navigation.query = "";
    view.rerender(<SponsorRoiTrendSection defaultTimeRange="quarter" showTimeRangeSelector />);
    expect(screen.getByTestId("exec-roi-trend-range-quarter")).toHaveAttribute("aria-current", "page");
    expect(screen.getByTestId("exec-roi-trend-range-year")).not.toHaveAttribute("aria-current");
  });

});
