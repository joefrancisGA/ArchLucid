import { act, fireEvent, render, screen } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { ReviewWorkspaceStaleBanner } from "@/components/reviews/ReviewWorkspaceStaleBanner";

const summaryByRunId = new Map<string, {
  authorityLifecyclePhase: string;
  hasGoldenManifest: boolean;
  runDegradedExecution: boolean;
  legacyRunStatus?: string;
}>();
const refetch = vi.fn();

vi.mock("@/hooks/use-run-summary-query", () => ({
  useRunSummaryQuery: (runId: string) => ({
    data: summaryByRunId.get(runId),
    refetch,
  }),
}));

describe("ReviewWorkspaceStaleBanner", () => {
  beforeEach(() => {
    refetch.mockReset();
    summaryByRunId.clear();
    summaryByRunId.set("run-a", {
      authorityLifecyclePhase: "committed",
      hasGoldenManifest: true,
      runDegradedExecution: false,
    });
    summaryByRunId.set("run-b", {
      authorityLifecyclePhase: "in-review",
      hasGoldenManifest: false,
      runDegradedExecution: false,
    });
  });

  it("does not carry the previous run baseline into a client-side run transition", () => {
    const { rerender } = render(<ReviewWorkspaceStaleBanner runId="run-a" />);

    rerender(<ReviewWorkspaceStaleBanner runId="run-b" />);

    expect(screen.queryByTestId("review-workspace-stale-banner")).not.toBeInTheDocument();
  });

  it("keeps the stale warning visible when refresh returns no data", async () => {
    refetch.mockResolvedValue({ data: undefined });
    const { rerender } = render(<ReviewWorkspaceStaleBanner runId="run-a" />);

    summaryByRunId.set("run-a", {
      authorityLifecyclePhase: "in-review",
      hasGoldenManifest: true,
      runDegradedExecution: false,
    });
    rerender(<ReviewWorkspaceStaleBanner runId="run-a" />);

    expect(screen.getByTestId("review-workspace-stale-banner")).toBeInTheDocument();

    await act(async () => {
      fireEvent.click(screen.getByRole("button", { name: "Refresh review" }));
      await Promise.resolve();
    });

    expect(refetch).toHaveBeenCalledTimes(1);
    expect(screen.getByTestId("review-workspace-stale-banner")).toBeInTheDocument();
  });

  it("does not clear the warning when refetch fails with cached data", async () => {
    const { rerender } = render(<ReviewWorkspaceStaleBanner runId="run-a" />);
    const changed = { authorityLifecyclePhase: "in-review", hasGoldenManifest: true, runDegradedExecution: false };
    summaryByRunId.set("run-a", changed);
    refetch.mockResolvedValue({ data: changed, isError: true });
    rerender(<ReviewWorkspaceStaleBanner runId="run-a" />);

    await act(async () => fireEvent.click(screen.getByRole("button", { name: "Refresh review" })));
    expect(screen.getByTestId("review-workspace-stale-banner")).toBeInTheDocument();
  });

  it("does not let a previous review refresh clear the active review's warning", async () => {
    type Summary = NonNullable<ReturnType<typeof summaryByRunId.get>>;
    let finishPrevious!: (result: { data: Summary; isError: boolean }) => void;
    refetch.mockReturnValueOnce(new Promise((resolve) => { finishPrevious = resolve; }));
    const { rerender } = render(<ReviewWorkspaceStaleBanner runId="run-a" />);
    const previous = { authorityLifecyclePhase: "in-review", hasGoldenManifest: true, runDegradedExecution: false };
    summaryByRunId.set("run-a", previous);
    rerender(<ReviewWorkspaceStaleBanner runId="run-a" />);
    fireEvent.click(screen.getByRole("button", { name: "Refresh review" }));

    rerender(<ReviewWorkspaceStaleBanner runId="run-b" />);
    summaryByRunId.set("run-b", { ...previous, authorityLifecyclePhase: "committed" });
    rerender(<ReviewWorkspaceStaleBanner runId="run-b" />);
    expect(screen.getByTestId("review-workspace-stale-banner")).toBeInTheDocument();

    await act(async () => finishPrevious({ data: previous, isError: false }));
    expect(screen.getByTestId("review-workspace-stale-banner")).toBeInTheDocument();
  });

  it("clears the stale warning after refresh returns an updated summary", async () => {
    const { rerender } = render(<ReviewWorkspaceStaleBanner runId="run-a" />);
    const updated = {
      authorityLifecyclePhase: "in-review",
      hasGoldenManifest: true,
      runDegradedExecution: false,
    };
    summaryByRunId.set("run-a", updated);
    refetch.mockResolvedValue({ data: updated });
    rerender(<ReviewWorkspaceStaleBanner runId="run-a" />);

    expect(screen.getByTestId("review-workspace-stale-banner")).toBeInTheDocument();
    await act(async () => {
      fireEvent.click(screen.getByRole("button", { name: "Refresh review" }));
    });

    expect(refetch).toHaveBeenCalledTimes(1);
    expect(screen.queryByTestId("review-workspace-stale-banner")).not.toBeInTheDocument();
  });

  it("shows the stale warning when only the mutable run status changes", () => {
    const { rerender } = render(<ReviewWorkspaceStaleBanner runId="run-a" />);

    summaryByRunId.set("run-a", {
      authorityLifecyclePhase: "committed",
      hasGoldenManifest: true,
      runDegradedExecution: false,
      legacyRunStatus: "Completed",
    });
    rerender(<ReviewWorkspaceStaleBanner runId="run-a" />);

    expect(screen.getByTestId("review-workspace-stale-banner")).toBeInTheDocument();
  });
});
