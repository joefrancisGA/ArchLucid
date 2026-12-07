import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

vi.mock("@/lib/api", () => ({
  fetchWeeklyDigestHealth: vi.fn(),
}));

import { WeeklyDigestHealthBanner } from "@/components/digests/WeeklyDigestHealthBanner";
import { fetchWeeklyDigestHealth } from "@/lib/api";

const healthRow = {
  enabledAdvisoryScheduleCount: 1,
  digestSubscriptionCount: 1,
  enabledDigestSubscriptionCount: 1,
  digestSubscriptionsByEmailChannel: 1,
  digestSubscriptionsBySlackChannel: 0,
  digestSubscriptionsByTeamsChannel: 0,
  executiveEmailDigestIsConfigured: true,
  executiveEmailDigestEnabled: true,
  executiveDigestRecipientCount: 1,
  executiveDigestIanaTimeZoneId: "UTC",
  executiveDigestDayOfWeek: 1,
  executiveDigestHourOfDay: 8,
  setupGaps: [],
};

describe("WeeklyDigestHealthBanner", () => {
  beforeEach(() => {
    vi.mocked(fetchWeeklyDigestHealth).mockReset();
  });

  it("offers refresh when digest health load fails", async () => {
    vi.mocked(fetchWeeklyDigestHealth).mockRejectedValueOnce(new Error("network")).mockResolvedValueOnce(healthRow);

    render(<WeeklyDigestHealthBanner />);

    expect(await screen.findByText("Digest health is temporarily unavailable.")).toBeInTheDocument();
    fireEvent.click(screen.getByRole("button", { name: "Refresh" }));

    await waitFor(() => {
      expect(fetchWeeklyDigestHealth).toHaveBeenCalledTimes(2);
    });

    expect(await screen.findByTestId("digest-overall-status")).toBeInTheDocument();
  });

  it("offers refresh in load-only failure mode", async () => {
    vi.mocked(fetchWeeklyDigestHealth).mockRejectedValue(new Error("network"));

    render(<WeeklyDigestHealthBanner loadOnly />);

    expect(await screen.findByTestId("weekly-digest-health-load-failed")).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Refresh" })).toBeInTheDocument();
  });
});