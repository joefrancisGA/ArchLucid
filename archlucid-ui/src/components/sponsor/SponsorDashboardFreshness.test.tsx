import { QueryClient, QueryClientProvider, useQuery } from "@tanstack/react-query";
import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { operatorQueryKeys } from "@/lib/query/operator-query-keys";
import { SponsorDashboardDataProvider, useSponsorDashboardData } from "./SponsorDashboardDataContext";

const fetchBundle = vi.hoisted(() => vi.fn());
const key = [...operatorQueryKeys.sponsorDashboardBundlePrefix, "freshness-test-scope"] as const;

vi.mock("@/hooks/use-sponsor-dashboard-bundle-query", () => ({
  useSponsorDashboardBundleQuery: () => useQuery({ queryKey: key, queryFn: fetchBundle, staleTime: Infinity, retry: false }),
}));

function DashboardProbe() {
  const { lastRefreshedAt, refreshing, refreshDashboard, summaryError } = useSponsorDashboardData();
  return (
    <>
      <output data-testid="dashboard-freshness">{lastRefreshedAt?.toISOString() ?? "not refreshed"}</output>
      {summaryError === null ? null : <output>Dashboard error</output>}
      <button type="button" disabled={refreshing} onClick={() => void refreshDashboard()}>Refresh dashboard</button>
    </>
  );
}

function renderDashboard(client: QueryClient) {
  return render(
    <QueryClientProvider client={client}>
      <SponsorDashboardDataProvider><DashboardProbe /></SponsorDashboardDataProvider>
    </QueryClientProvider>,
  );
}

describe("Sponsor dashboard refresh status", () => {
  beforeEach(() => {
    fetchBundle.mockReset();
    fetchBundle.mockRejectedValue(new Error("Dashboard is unavailable"));
  });

  it("does not label the dashboard refreshed when its initial request fails", async () => {
    renderDashboard(new QueryClient());

    await screen.findByText("Dashboard error");
    expect(screen.getByTestId("dashboard-freshness")).toHaveTextContent("not refreshed");
  });

  it("keeps the last successful time and issues one read when a manual refresh fails", async () => {
    const client = new QueryClient();
    const originalTime = "2026-01-08T15:30:00.000Z";
    client.setQueryData(
      key,
      { sponsorReport: { systemCount: 1 }, complianceDriftTrend: [] },
      { updatedAt: Date.parse(originalTime) },
    );
    renderDashboard(client);

    const refresh = screen.getByRole("button", { name: "Refresh dashboard" });
    fireEvent.click(refresh);
    await screen.findByText("Dashboard error");
    await waitFor(() => expect(refresh).toBeEnabled());
    expect(fetchBundle).toHaveBeenCalledOnce();
    expect(screen.getByTestId("dashboard-freshness")).toHaveTextContent(originalTime);
  });
});
