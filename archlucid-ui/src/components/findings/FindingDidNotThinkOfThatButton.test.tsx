import { act, fireEvent, render, screen, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { FindingDidNotThinkOfThatButton } from "./FindingDidNotThinkOfThatButton";

vi.mock("@/components/WorkspaceModeProvider", () => ({
  useWorkspaceMode: () => ({ isWorkingMode: true, mode: "working", mounted: true }),
}));

const getFindingInsightSignalStatus = vi.fn();
const postFindingInsightSignal = vi.fn();

vi.mock("@/lib/api/finding-insight-signal-api", () => ({
  getFindingInsightSignalStatus: (...args: unknown[]) => getFindingInsightSignalStatus(...args),
  postFindingInsightSignal: (...args: unknown[]) => postFindingInsightSignal(...args),
}));

describe("FindingDidNotThinkOfThatButton", () => {
  beforeEach(() => {
    getFindingInsightSignalStatus.mockReset();
    postFindingInsightSignal.mockReset();
    getFindingInsightSignalStatus.mockResolvedValue({ kinds: [] });
    postFindingInsightSignal.mockResolvedValue(undefined);
  });

  it("posts DidNotThinkOfThat and shows status tag after success", async () => {
    render(<FindingDidNotThinkOfThatButton runId="run-1" findingId="finding-1" />);

    await waitFor(() => {
      expect(getFindingInsightSignalStatus).toHaveBeenCalledWith("run-1", "finding-1");
    });

    fireEvent.click(screen.getByRole("button", { name: /mark finding finding-1 as not thought of/i }));

    await waitFor(() => {
      expect(postFindingInsightSignal).toHaveBeenCalledWith("run-1", "finding-1", "DidNotThinkOfThat");
    });

    expect(screen.getByText("Not thought of")).toBeInTheDocument();
  });

  it("does not erase a recorded signal when its initial status lookup finishes late", async () => {
    let resolveStatus!: (value: { kinds: [] }) => void;
    const status = new Promise<{ kinds: [] }>((resolve) => { resolveStatus = resolve; });
    getFindingInsightSignalStatus.mockReturnValueOnce(status);

    render(<FindingDidNotThinkOfThatButton runId="run-1" findingId="finding-1" />);
    fireEvent.click(screen.getByRole("button", { name: /not thought of/i }));
    expect(await screen.findByText("Not thought of")).toBeInTheDocument();

    await act(async () => { resolveStatus({ kinds: [] }); await status; });

    expect(screen.getByText("Not thought of")).toBeInTheDocument();
    expect(screen.queryByRole("button", { name: /not thought of/i })).not.toBeInTheDocument();
  });

  it("does not show a previous finding's signal when that lookup finishes late", async () => {
    let resolvePrevious!: (value: { kinds: string[] }) => void;
    const previous = new Promise<{ kinds: string[] }>((resolve) => { resolvePrevious = resolve; });
    getFindingInsightSignalStatus.mockReturnValueOnce(previous);

    const { rerender } = render(<FindingDidNotThinkOfThatButton runId="run-1" findingId="finding-1" />);
    rerender(<FindingDidNotThinkOfThatButton runId="run-1" findingId="finding-2" />);
    await waitFor(() => expect(getFindingInsightSignalStatus).toHaveBeenLastCalledWith("run-1", "finding-2"));

    await act(async () => { resolvePrevious({ kinds: ["DidNotThinkOfThat"] }); await previous; });

    expect(screen.getByRole("button", { name: /mark finding finding-2 as not thought of/i })).toBeInTheDocument();
    expect(screen.queryByText("Not thought of")).not.toBeInTheDocument();
  });

  it("shows status tag when signal already recorded", async () => {
    getFindingInsightSignalStatus.mockResolvedValue({ kinds: ["DidNotThinkOfThat"] });

    render(<FindingDidNotThinkOfThatButton runId="run-1" findingId="finding-2" />);

    await waitFor(() => {
      expect(screen.getByText("Not thought of")).toBeInTheDocument();
    });

    expect(screen.queryByRole("button", { name: /not thought of/i })).not.toBeInTheDocument();
  });
});
