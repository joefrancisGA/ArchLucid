import { render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";

import { TrialFunnelOverviewSection } from "./TrialFunnelOverviewSection";

describe("TrialFunnelOverviewSection (ASPECTS-FE-D-44169)", () => {
  it("shows loading labels on KPI tiles until overview data arrives", () => {
    render(<TrialFunnelOverviewSection data={null} loadState="loading" maxStageCount={1} />);

    const loadingLabels = screen.getAllByText("Loading…");
    expect(loadingLabels.length).toBeGreaterThanOrEqual(4);
    expect(screen.queryByText(/^0$/)).not.toBeInTheDocument();
  });
});