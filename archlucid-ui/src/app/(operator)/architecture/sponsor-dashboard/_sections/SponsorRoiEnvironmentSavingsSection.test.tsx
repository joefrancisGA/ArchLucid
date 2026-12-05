import { fireEvent, render, screen } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

const useSponsorRoiEnvironmentSavingsQuery = vi.fn();

vi.mock("@/hooks/use-sponsor-roi-environment-savings-query", () => ({
  useSponsorRoiEnvironmentSavingsQuery: (...args: unknown[]) =>
    useSponsorRoiEnvironmentSavingsQuery(...args),
}));

import { SponsorRoiEnvironmentSavingsSection } from "./SponsorRoiEnvironmentSavingsSection";

describe("SponsorRoiEnvironmentSavingsSection", () => {
  beforeEach(() => {
    vi.clearAllMocks();
  });

  it("shows empty copy only when load succeeds with no slices", () => {
    useSponsorRoiEnvironmentSavingsQuery.mockReturnValue({
      data: [],
      isPending: false,
      isError: false,
      error: null,
      refetch: vi.fn(),
    });

    render(<SponsorRoiEnvironmentSavingsSection />);

    expect(screen.getByText(/No tagged environment savings yet/i)).toBeInTheDocument();
    expect(screen.queryByTestId("exec-roi-environment-load-failed")).not.toBeInTheDocument();
  });

  it("keeps negative, zero and missing amounts distinct and omits the share bar for mixed signs", () => {
    useSponsorRoiEnvironmentSavingsQuery.mockReturnValue({
      data: [
        { environment: "loss", estimatedUsdSavings: -25 },
        { environment: "measured zero", estimatedUsdSavings: 0 },
        { environment: "unknown", estimatedUsdSavings: null },
        { environment: "gain", estimatedUsdSavings: 50 },
      ],
      isPending: false,
      isError: false,
    });

    render(<SponsorRoiEnvironmentSavingsSection />);
    expect(screen.getByText("loss").closest("li")).toHaveTextContent("-$25");
    expect(screen.getByText("measured zero").closest("li")).toHaveTextContent("$0");
    expect(screen.getByText("unknown").closest("li")).toHaveTextContent("Amount not returned");
    expect(screen.getByText("gain").closest("li")).toHaveTextContent("$50");
    expect(screen.getByText(/share bar is not shown when an environment has negative savings/i)).toBeInTheDocument();
    expect(screen.queryByTestId("exec-roi-environment-share-bar")).not.toBeInTheDocument();
  });

  it("does not give measured zero a slice of positive savings", () => {
    useSponsorRoiEnvironmentSavingsQuery.mockReturnValue({
      data: [
        { environment: "zero", estimatedUsdSavings: 0 },
        { environment: "gain", estimatedUsdSavings: 50 },
      ],
      isPending: false,
      isError: false,
    });

    render(<SponsorRoiEnvironmentSavingsSection />);
    const chart = screen.getByTestId("exec-roi-environment-share-bar");
    expect(chart.children).toHaveLength(1);
    expect((chart.firstElementChild as HTMLElement | null)?.style.flexGrow).toBe("1");
  });

  it("shows load failure with retry instead of empty savings copy", () => {
    const refetch = vi.fn();
    useSponsorRoiEnvironmentSavingsQuery.mockReturnValue({
      data: undefined,
      isPending: false,
      isError: true,
      error: new Error("HTTP 503"),
      refetch,
    });

    render(<SponsorRoiEnvironmentSavingsSection />);

    expect(screen.getByTestId("exec-roi-environment-load-failed")).toBeInTheDocument();
    expect(screen.queryByText(/No tagged environment savings yet/i)).not.toBeInTheDocument();

    fireEvent.click(screen.getByTestId("exec-roi-environment-retry"));
    expect(refetch).toHaveBeenCalledTimes(1);
  });
});
