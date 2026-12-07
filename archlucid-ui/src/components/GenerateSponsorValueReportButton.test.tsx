import { fireEvent, render, screen } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { GenerateSponsorValueReportButton } from "@/components/GenerateSponsorValueReportButton";

vi.mock("@/hooks/use-operate-capability", () => ({
  useOperateCapability: vi.fn(() => true),
}));

vi.mock("@/hooks/use-pilot-roi-baseline-completeness", () => ({
  usePilotRoiBaselineCompleteness: vi.fn(),
}));

import { usePilotRoiBaselineCompleteness } from "@/hooks/use-pilot-roi-baseline-completeness";

describe("GenerateSponsorValueReportButton", () => {
  beforeEach(() => {
    vi.mocked(usePilotRoiBaselineCompleteness).mockReturnValue({
      loading: false,
      complete: true,
      loadFailure: null,
      reload: vi.fn(),
    });
  });

  it("disables generate while ROI baseline posture is loading", () => {
    vi.mocked(usePilotRoiBaselineCompleteness).mockReturnValue({
      loading: true,
      complete: null,
      loadFailure: null,
      reload: vi.fn(),
    });

    render(<GenerateSponsorValueReportButton />);

    expect(screen.getByRole("button", { name: /generate sponsor report/i })).toBeDisabled();
    expect(screen.getByText(/checking roi baseline posture/i)).toHaveAttribute("aria-busy", "true");
  });

  it("disables generate and surfaces failure when baseline load fails", () => {
    vi.mocked(usePilotRoiBaselineCompleteness).mockReturnValue({
      loading: false,
      complete: null,
      loadFailure: {
        message: "Baseline unavailable",
        problem: null,
        correlationId: null,
        httpStatus: 503,
        retryAfterSeconds: null,
      },
      reload: vi.fn(),
    });

    render(<GenerateSponsorValueReportButton />);

    expect(screen.getByRole("button", { name: /generate sponsor report/i })).toBeDisabled();
    expect(screen.getByRole("button", { name: "Retry" })).toBeInTheDocument();
  });

  it("calls reload when baseline failure retry is activated", () => {
    const reload = vi.fn();

    vi.mocked(usePilotRoiBaselineCompleteness).mockReturnValue({
      loading: false,
      complete: null,
      loadFailure: {
        message: "Baseline unavailable",
        problem: null,
        correlationId: null,
        httpStatus: 503,
        retryAfterSeconds: null,
      },
      reload,
    });

    render(<GenerateSponsorValueReportButton />);

    fireEvent.click(screen.getByRole("button", { name: "Retry" }));

    expect(reload).toHaveBeenCalledTimes(1);
  });
});