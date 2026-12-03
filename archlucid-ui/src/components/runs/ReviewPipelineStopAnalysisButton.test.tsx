import { act, fireEvent, render, screen, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { ReviewPipelineStopAnalysisButton } from "@/components/runs/ReviewPipelineStopAnalysisButton";

const requestReviewPipelineStopAnalysis = vi.fn();

vi.mock("@/lib/operations/review-pipeline-stop-analysis", async (importOriginal) => {
  const actual = await importOriginal<typeof import("@/lib/operations/review-pipeline-stop-analysis")>();

  return {
    ...actual,
    requestReviewPipelineStopAnalysis: (...args: unknown[]) => requestReviewPipelineStopAnalysis(...args),
  };
});

vi.mock("@/lib/await-minimum-visible-duration", () => ({
  awaitMinimumVisibleDuration: vi.fn(async () => undefined),
}));

vi.mock("@/lib/toast", () => ({
  showError: vi.fn(),
}));

describe("ReviewPipelineStopAnalysisButton", () => {
  beforeEach(() => {
    requestReviewPipelineStopAnalysis.mockReset();
    requestReviewPipelineStopAnalysis.mockResolvedValue(undefined);
  });

  it("shows a durable outcome after stop analysis is requested", async () => {
    render(<ReviewPipelineStopAnalysisButton runId="run-1" />);

    fireEvent.click(screen.getByTestId("review-pipeline-stop-analysis"));

    await waitFor(() => {
      expect(requestReviewPipelineStopAnalysis).toHaveBeenCalledWith("run-1");
      expect(screen.getByTestId("review-pipeline-stop-analysis-outcome")).toHaveTextContent(
        "Stop analysis requested",
      );
    });
  });

  it.each(["accepted", "failed"])("ignores a %s stop request from the previous review", async (outcome) => {
    const oldRequest = Promise.withResolvers<void>();
    requestReviewPipelineStopAnalysis.mockReturnValueOnce(oldRequest.promise);
    const { rerender } = render(<ReviewPipelineStopAnalysisButton runId="old-review" />);

    fireEvent.click(screen.getByTestId("review-pipeline-stop-analysis"));
    expect(requestReviewPipelineStopAnalysis).toHaveBeenCalledWith("old-review");
    rerender(<ReviewPipelineStopAnalysisButton runId="current-review" />);

    await act(async () => {
      if (outcome === "accepted") {
        oldRequest.resolve();
      } else {
        oldRequest.reject(new Error("Previous review failed"));
      }
    });

    expect(screen.queryByTestId("review-pipeline-stop-analysis-outcome")).not.toBeInTheDocument();
    expect(screen.queryByTestId("review-pipeline-stop-analysis-inline-error")).not.toBeInTheDocument();
    expect(screen.getByTestId("review-pipeline-stop-analysis")).toBeEnabled();
  });

  it("keeps the new review busy until its own request settles", async () => {
    const oldRequest = Promise.withResolvers<void>();
    const currentRequest = Promise.withResolvers<void>();
    requestReviewPipelineStopAnalysis.mockReturnValueOnce(oldRequest.promise).mockReturnValueOnce(currentRequest.promise);
    const { rerender } = render(<ReviewPipelineStopAnalysisButton runId="old-review" />);

    fireEvent.click(screen.getByTestId("review-pipeline-stop-analysis"));
    rerender(<ReviewPipelineStopAnalysisButton runId="current-review" />);
    fireEvent.click(screen.getByTestId("review-pipeline-stop-analysis"));
    expect(requestReviewPipelineStopAnalysis).toHaveBeenNthCalledWith(2, "current-review");

    await act(async () => oldRequest.resolve());
    expect(screen.getByTestId("review-pipeline-stop-analysis")).toBeDisabled();
    expect(screen.queryByTestId("review-pipeline-stop-analysis-outcome")).not.toBeInTheDocument();

    await act(async () => currentRequest.resolve());
    expect(screen.getByTestId("review-pipeline-stop-analysis-outcome")).toHaveTextContent("Stop analysis requested");
  });
});
