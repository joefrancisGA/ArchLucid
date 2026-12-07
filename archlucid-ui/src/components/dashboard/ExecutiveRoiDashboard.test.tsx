import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

vi.mock("@/hooks/use-roi-dashboard-queries", () => ({
  useSponsorRoiAggregatesQuery: () => ({
    data: {
      timeSavedHours: 12,
      decisionsAutomated: 3,
      complianceRisksMitigated: 1,
    },
    error: null,
  }),
}));

import { SponsorRoiDashboard } from "@/components/dashboard/ExecutiveRoiDashboard";

describe("SponsorRoiDashboard (ExecutiveRoiDashboard)", () => {
  it("does not expose internal API route wording in buyer copy", () => {
    render(<SponsorRoiDashboard />);

    expect(screen.queryByText(/GET \/v1\/analytics\/roi/)).toBeNull();
    expect(screen.getByText(/Tenant-wide impact metrics/)).toBeInTheDocument();
  });
});