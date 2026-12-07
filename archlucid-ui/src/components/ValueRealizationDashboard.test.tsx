import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { ValueRealizationDashboard } from "@/components/ValueRealizationDashboard";

vi.mock("@/hooks/use-roi-dashboard-queries", () => ({
  useArchitectureTelemetryRoiQuery: vi.fn(),
}));

import { useArchitectureTelemetryRoiQuery } from "@/hooks/use-roi-dashboard-queries";

describe("ValueRealizationDashboard", () => {
  it("announces loading with aria-busy", () => {
    vi.mocked(useArchitectureTelemetryRoiQuery).mockReturnValue({
      data: undefined,
      isPending: true,
      isError: false,
      error: null,
    } as never);

    render(<ValueRealizationDashboard />);

    const loading = screen.getByTestId("value-realization-loading");
    expect(loading).toHaveAttribute("aria-busy", "true");
    expect(loading).toHaveAttribute("role", "status");
  });

  it("renders empty-state honesty when telemetry has no credible metrics", () => {
    vi.mocked(useArchitectureTelemetryRoiQuery).mockReturnValue({
      data: { totalRuns: 0, totalHoursSaved: 0, averageTimeToCommitMs: 0 },
      isPending: false,
      isError: false,
      error: null,
    } as never);

    render(<ValueRealizationDashboard />);

    expect(screen.getByTestId("value-realization-empty")).toBeInTheDocument();
    expect(screen.getByRole("status")).toBeInTheDocument();
  });
});