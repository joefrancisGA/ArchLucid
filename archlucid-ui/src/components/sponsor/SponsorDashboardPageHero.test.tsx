import { fireEvent, render, screen } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { ARCHITECTURE_SPONSOR_DASHBOARD_CLAIM_DISCIPLINE } from "@/lib/architecture/architecture-sponsor-dashboard-evidence-copy";
import { SPONSOR_DASHBOARD_HREF } from "@/lib/sponsor-dashboard-route";
import { BUYER_SPONSOR_SUMMARY_VOCABULARY } from "@/lib/vocabulary/buyer-surface-vocabulary";
import {
  SPONSOR_DASHBOARD_PAGE_SUBTITLE_BUYER,
  executiveDashboardPageSubtitle,
} from "@/lib/sponsor-dashboard-page-copy";

const refreshDashboard = vi.fn(async () => undefined);
let refreshing = false;

vi.mock("next/navigation", () => ({
  usePathname: () => SPONSOR_DASHBOARD_HREF,
}));

vi.mock("@/lib/demo-ui-env", async (importOriginal) => {
  const actual = await importOriginal<typeof import("@/lib/demo-ui-env")>();

  return {
    ...actual,
    isBuyerPolishedOperatorShellEnv: () => false,
  };
});

vi.mock("@/hooks/useProductionDeskChrome", () => ({
  useProductionEvalChrome: (): boolean => false,
  useProductionDeskChrome: (): boolean => true,
}));

vi.mock("@/components/usability/PageContextualHelpButton", () => ({
  PageContextualHelpButton: () => <div data-testid="page-contextual-help-button">Help</div>,
}));

vi.mock("@/components/sponsor/SponsorDashboardDataContext", () => ({
  useSponsorDashboardData: () => ({
    refreshing,
    lastRefreshedAt: new Date("2026-07-09T12:00:00.000Z"),
    refreshDashboard,
  }),
}));

import { SponsorDashboardPageHero } from "@/components/sponsor/SponsorDashboardPageHero";

describe("SponsorDashboardPageHero", () => {
  const v = BUYER_SPONSOR_SUMMARY_VOCABULARY;

  beforeEach(() => {
    refreshing = false;
    refreshDashboard.mockClear();
  });

  it("renders h1, help, refresh, and header Start only when the dashboard is empty", () => {
    render(<SponsorDashboardPageHero dashboardEmpty />);

    expect(screen.getByTestId("sponsor-dashboard-page-hero")).toHaveAttribute("data-dashboard-empty", "true");
    expect(screen.getByTestId("architecture-sponsor-dashboard-claim-discipline")).toHaveTextContent(
      ARCHITECTURE_SPONSOR_DASHBOARD_CLAIM_DISCIPLINE.slice(0, 40),
    );
    expect(screen.getByRole("heading", { level: 2, name: v.portfolioPageTitle })).toBeInTheDocument();
    expect(screen.getByText(executiveDashboardPageSubtitle())).toBeInTheDocument();
    expect(screen.getByText(SPONSOR_DASHBOARD_PAGE_SUBTITLE_BUYER)).toBeInTheDocument();
    expect(screen.queryByText(v.portfolioPageNextStep)).not.toBeInTheDocument();
    expect(screen.getByTestId("page-contextual-help-button")).toBeInTheDocument();
    expect(screen.getByTestId("sponsor-dashboard-refresh-button")).toBeInTheDocument();
    expect(screen.getByTestId("sponsor-dashboard-last-refreshed")).toHaveTextContent(/Last refreshed:/i);
    expect(screen.getByTestId("sponsor-dashboard-hero-start-review")).toHaveAttribute("href", "/architecture/reviews/new");
    expect(screen.getByTestId("sponsor-dashboard-hero-start-review")).toHaveTextContent(v.emptyStatePrimaryAction);
    expect(screen.queryByRole("link", { name: v.portfolioPageLearnMoreLabel })).toBeNull();
    expect(screen.queryByRole("button", { name: v.emptyStateSecondaryAction })).not.toBeInTheDocument();

    fireEvent.click(screen.getByTestId("sponsor-dashboard-refresh-button"));

    expect(refreshDashboard).toHaveBeenCalledTimes(1);
  });

  it("omits header Start when metrics are available but keeps help, refresh, and learn-more", () => {
    render(<SponsorDashboardPageHero dashboardEmpty={false} />);

    expect(screen.getByTestId("sponsor-dashboard-page-hero")).toHaveAttribute("data-dashboard-empty", "false");
    expect(screen.getByText(executiveDashboardPageSubtitle())).toBeInTheDocument();
    expect(screen.queryByText(v.portfolioPageNextStep)).not.toBeInTheDocument();
    expect(screen.getByTestId("page-contextual-help-button")).toBeInTheDocument();
    expect(screen.getByTestId("sponsor-dashboard-refresh-button")).toBeInTheDocument();
    expect(screen.queryByTestId("sponsor-dashboard-hero-start-review")).toBeNull();
    expect(screen.getByRole("link", { name: v.portfolioPageLearnMoreLabel })).toBeInTheDocument();
  });

  it("prevents a second refresh while the sponsor dashboard is refreshing", () => {
    const { rerender } = render(<SponsorDashboardPageHero dashboardEmpty={false} />);
    const refresh = screen.getByTestId("sponsor-dashboard-refresh-button");
    expect(refresh).toBeEnabled();
    fireEvent.click(refresh);

    refreshing = true;
    rerender(<SponsorDashboardPageHero dashboardEmpty={false} />);

    expect(refresh).toBeDisabled();
    expect(refresh).toHaveAttribute("aria-busy", "true");
    expect(screen.getByTestId("sponsor-dashboard-last-refreshed")).not.toHaveTextContent(/Last refreshed:/i);
    fireEvent.click(refresh);
    expect(refreshDashboard).toHaveBeenCalledTimes(1);
  });
});
