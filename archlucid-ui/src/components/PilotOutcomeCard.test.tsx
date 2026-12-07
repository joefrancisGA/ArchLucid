import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { PilotOutcomeCard } from "@/components/PilotOutcomeCard";

const usePilotOutcomeSummaryQuery = vi.hoisted(() => vi.fn());

vi.mock("@/hooks/use-pilot-outcome-summary-query", () => ({
  usePilotOutcomeSummaryQuery,
}));

describe("PilotOutcomeCard live regions", () => {
  it("marks loading with role=status and aria-busy", () => {
    usePilotOutcomeSummaryQuery.mockReturnValue({
      isPending: true,
      isError: false,
      data: undefined,
      error: null,
    });

    render(<PilotOutcomeCard />);

    const loading = screen.getByText("Loading…");
    expect(loading).toHaveAttribute("role", "status");
    expect(loading).toHaveAttribute("aria-busy", "true");
  });

  it("marks query errors with role=alert", () => {
    usePilotOutcomeSummaryQuery.mockReturnValue({
      isPending: false,
      isError: true,
      data: undefined,
      error: new Error("Network error"),
    });

    render(<PilotOutcomeCard />);

    expect(screen.getByRole("alert")).toHaveTextContent("Data unavailable — Network error");
  });
});