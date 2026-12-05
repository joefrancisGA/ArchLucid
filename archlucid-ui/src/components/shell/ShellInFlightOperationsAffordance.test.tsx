import { act, fireEvent, render, screen, waitFor } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import { ShellInFlightOperationsAffordance } from "@/components/shell/ShellInFlightOperationsAffordance";
import { cancelOperation, getOperation } from "@/lib/api/operations-api";
import { ApiRequestError } from "@/lib/api-request-error";
import { buildCancelAbandonInFlightClarity } from "@/lib/operations/cancel-abandon-in-flight-clarity";
import {
  getInFlightOperations,
  resetInFlightOperationsForTests,
  trackInFlightOperation,
} from "@/lib/operations/in-flight-operations-store";
import { requestOpenShellInFlightOperations } from "@/lib/operations/open-shell-in-flight-event";

vi.mock("next/navigation", () => ({
  usePathname: () => "/",
  useRouter: () => ({ refresh: vi.fn(), push: vi.fn(), replace: vi.fn() }),
  useSearchParams: () => new URLSearchParams(),
}));

vi.mock("@/lib/api/operations-api", () => ({
  getOperation: vi.fn(async () => ({
    operationId: "run:demo",
    state: "Running",
    stepLabel: "Agents running",
    heartbeatUtc: new Date().toISOString(),
    resultRef: { runId: "demo" },
  })),
  cancelOperation: vi.fn(async () => undefined),
}));

vi.mock("@/lib/toast", () => ({
  showError: vi.fn(),
}));

const reviewFinishedToast = vi.hoisted(() => vi.fn());
vi.mock("sonner", () => ({
  toast: { info: reviewFinishedToast, success: vi.fn(), message: vi.fn() },
}));

const commitHrefIfChanged = vi.hoisted(() => vi.fn(() => false));

vi.mock("@/lib/navigation/replace-if-href-changed", async (importOriginal) => {
  const actual = await importOriginal<typeof import("@/lib/navigation/replace-if-href-changed")>();

  return {
    ...actual,
    commitHrefIfChanged,
  };
});

describe("ShellInFlightOperationsAffordance", () => {
  beforeEach(() => {
    resetInFlightOperationsForTests();
    vi.mocked(cancelOperation).mockReset();
    vi.mocked(cancelOperation).mockResolvedValue(undefined);
    commitHrefIfChanged.mockClear();
    window.history.replaceState(null, "", "/");
  });

  afterEach(() => {
    resetInFlightOperationsForTests();
  });

  it("renders nothing when idle", () => {
    const { container } = render(<ShellInFlightOperationsAffordance />);
    expect(container).toBeEmptyDOMElement();
  });

  it("hides the trigger when only terminal operations remain in the hold window", () => {
    trackInFlightOperation({
      operationId: "run:demo",
      title: "Architecture review analysis",
      href: "/architecture/reviews/demo",
      runId: "demo",
      stepLabel: "Agent execution failed",
      state: "Failed",
    });

    const { container } = render(<ShellInFlightOperationsAffordance />);
    expect(container).toBeEmptyDOMElement();
  });

  it("shows trigger and aria-live rows for tracked operations", async () => {
    trackInFlightOperation({
      operationId: "run:demo",
      title: "Architecture review analysis",
      href: "/architecture/reviews/demo",
      runId: "demo",
      stepLabel: "Queued",
      state: "Pending",
    });

    render(<ShellInFlightOperationsAffordance />);

    expect(screen.getByTestId("shell-in-flight-operations-trigger")).toHaveTextContent(
      "1 in progress",
    );

    screen.getByTestId("shell-in-flight-operations-trigger").click();

    expect(await screen.findByTestId("shell-in-flight-operations-panel")).toBeInTheDocument();
    const row = screen.getByTestId("shell-in-flight-operation-row");
    expect(row).toHaveAttribute("data-operation-id", "run:demo");
    expect(row.closest("ul")).toHaveAttribute("aria-live", "polite");
    expect(screen.getByText("Architecture review analysis")).toBeInTheDocument();
  });

  it("mounts wait/leave/stop clarity and Cancel without canceling on Open", async () => {
    const clarity = buildCancelAbandonInFlightClarity();

    trackInFlightOperation({
      operationId: "run:demo",
      title: "Architecture review analysis",
      href: "/architecture/reviews/demo",
      runId: "demo",
      stepLabel: "Queued",
      state: "Pending",
    });

    render(<ShellInFlightOperationsAffordance />);
    screen.getByTestId("shell-in-flight-operations-trigger").click();

    expect(await screen.findByTestId("shell-in-flight-cancel-abandon-clarity")).toBeInTheDocument();
    expect(screen.getByText(clarity.panelHeaderOneLiner)).toBeInTheDocument();
    expect(screen.getByTestId("shell-in-flight-operation-cancel")).toBeInTheDocument();
    expect(screen.getByRole("link", { name: "Open" })).toHaveAttribute(
      "href",
      "/architecture/reviews/demo",
    );

    screen.getByRole("link", { name: "Open" }).click();
    expect(cancelOperation).not.toHaveBeenCalled();
  });

  it("requires confirmation before cancelOperation runs", async () => {
    trackInFlightOperation({
      operationId: "run:demo",
      title: "Architecture review analysis",
      href: "/architecture/reviews/demo",
      runId: "demo",
      stepLabel: "Queued",
      state: "Pending",
    });

    render(<ShellInFlightOperationsAffordance />);
    screen.getByTestId("shell-in-flight-operations-trigger").click();

    const cancelButton = await screen.findByTestId("shell-in-flight-operation-cancel");
    cancelButton.click();

    expect(cancelOperation).not.toHaveBeenCalled();
    expect(await screen.findByText("Stop this in-flight operation?")).toBeInTheDocument();

    (await screen.findByRole("button", { name: "Stop operation" })).click();

    await waitFor(() => {
      expect(cancelOperation).toHaveBeenCalledWith("run:demo");
    });
  });

  it("calls cancelOperation and patches CancelRequested on success", async () => {
    trackInFlightOperation({
      operationId: "run:demo",
      title: "Architecture review analysis",
      href: "/architecture/reviews/demo",
      runId: "demo",
      stepLabel: "Queued",
      state: "Pending",
    });

    render(<ShellInFlightOperationsAffordance />);
    screen.getByTestId("shell-in-flight-operations-trigger").click();

    const cancelButton = await screen.findByTestId("shell-in-flight-operation-cancel");
    cancelButton.click();
    (await screen.findByRole("button", { name: "Stop operation" })).click();

    await waitFor(() => {
      expect(cancelOperation).toHaveBeenCalledWith("run:demo");
    });

    await waitFor(() => {
      const row = getInFlightOperations().find((item) => item.operationId === "run:demo");
      expect(row?.state).toBe("CancelRequested");
      expect(row?.stepLabel).toBe("Cancel requested");
    });
  });

  it("keeps terminal state when an earlier cancel request completes", async () => {
    type OperationStatus = Awaited<ReturnType<typeof getOperation>>;
    let finishPoll!: (status: OperationStatus) => void;
    vi.mocked(getOperation).mockReturnValueOnce(new Promise<OperationStatus>((resolve) => {
      finishPoll = resolve;
    }));
    let finishCancel!: () => void;
    vi.mocked(cancelOperation).mockReturnValueOnce(new Promise<void>((resolve) => {
      finishCancel = resolve;
    }));
    trackInFlightOperation({
      operationId: "run:demo",
      title: "Architecture review analysis",
      href: "/architecture/reviews/demo",
      state: "Running",
    });

    render(<ShellInFlightOperationsAffordance />);
    fireEvent.click(screen.getByTestId("shell-in-flight-operations-trigger"));
    fireEvent.click(await screen.findByTestId("shell-in-flight-operation-cancel"));
    fireEvent.click(await screen.findByRole("button", { name: "Stop operation" }));

    await waitFor(() => expect(cancelOperation).toHaveBeenCalledWith("run:demo"));
    await act(async () => {
      finishPoll({ operationId: "run:demo", state: "Succeeded", stepLabel: "Complete", heartbeatUtc: "2026-11-20T01:35:00Z" });
    });
    expect(getInFlightOperations()[0]?.state).toBe("Succeeded");

    await act(async () => {
      finishCancel();
    });

    expect(getInFlightOperations()[0]).toMatchObject({ state: "Succeeded", stepLabel: "Complete" });
  });

  it("shows an error toast when cancel fails", async () => {
    vi.mocked(cancelOperation).mockRejectedValueOnce(new Error("Conflict"));

    trackInFlightOperation({
      operationId: "run:demo",
      title: "Architecture review analysis",
      href: "/architecture/reviews/demo",
      runId: "demo",
      stepLabel: "Running",
      state: "Running",
    });

    render(<ShellInFlightOperationsAffordance />);
    screen.getByTestId("shell-in-flight-operations-trigger").click();

    const cancelButton = await screen.findByTestId("shell-in-flight-operation-cancel");
    cancelButton.click();
    (await screen.findByRole("button", { name: "Stop operation" })).click();

    await waitFor(() => {
      expect(screen.getByTestId("shell-in-flight-cancel-failure-recovery")).toBeInTheDocument();
    });

    const row = getInFlightOperations().find((item) => item.operationId === "run:demo");
    expect(row?.state).toBe("Running");
  });

  it("reports publication winning Cancel only when the exact review independently reads as succeeded", async () => {
    vi.mocked(cancelOperation).mockImplementationOnce(async () => {
      vi.mocked(getOperation).mockResolvedValueOnce({
        operationId: "run:demo", state: "Succeeded", stepLabel: "Committed",
        heartbeatUtc: new Date().toISOString(), resultRef: { runId: "demo", jobId: null, downloadPath: null },
        currentStep: 1, totalSteps: 1,
      });
      throw new ApiRequestError("Conflict", { problem: null, correlationId: null, httpStatus: 409 });
    });

    trackInFlightOperation({
      operationId: "run:demo", title: "Architecture review analysis", href: "/architecture/reviews/demo",
      runId: "demo", stepLabel: "Running", state: "Running",
    });
    render(<ShellInFlightOperationsAffordance />);
    fireEvent.click(screen.getByTestId("shell-in-flight-operations-trigger"));
    fireEvent.click(await screen.findByTestId("shell-in-flight-operation-cancel"));
    expect(screen.queryByTestId("shell-in-flight-operations-panel")).not.toBeInTheDocument();
    fireEvent.click(await screen.findByRole("button", { name: "Stop operation" }));

    await waitFor(() => expect(reviewFinishedToast).toHaveBeenCalledWith(
      "Review finished before it could be canceled",
      expect.objectContaining({ action: expect.objectContaining({ label: "Open review" }) }),
    ));
    expect(getOperation).toHaveBeenLastCalledWith("run:demo");
    expect(screen.queryByTestId("shell-in-flight-cancel-failure-recovery")).not.toBeInTheDocument();
  });

  it("does not commit href churn when the popover mounts closed", async () => {
    trackInFlightOperation({
      operationId: "run:demo",
      title: "Architecture review analysis",
      href: "/architecture/reviews/demo",
      runId: "demo",
      stepLabel: "Queued",
      state: "Pending",
    });

    render(<ShellInFlightOperationsAffordance />);

    await waitFor(() => {
      expect(commitHrefIfChanged).not.toHaveBeenCalled();
    });
  });

  it("does not commit href churn when popstate matches the closed popover", async () => {
    trackInFlightOperation({
      operationId: "run:demo",
      title: "Architecture review analysis",
      href: "/architecture/reviews/demo",
      runId: "demo",
      stepLabel: "Queued",
      state: "Pending",
    });

    render(<ShellInFlightOperationsAffordance />);
    commitHrefIfChanged.mockClear();

    fireEvent.popState(window);

    await waitFor(() => {
      expect(commitHrefIfChanged).not.toHaveBeenCalled();
    });
  });

  it("opens the list when another surface asks to show in-progress work", async () => {
    trackInFlightOperation({
      operationId: "draft:11111111-1111-1111-1111-111111111111",
      title: "Structured brief suggestions",
      href: "/architecture/architectures/arch-001",
      architectureId: "arch-001",
      retainUntilConsumed: true,
    });

    render(<ShellInFlightOperationsAffordance />);

    expect(screen.queryByTestId("shell-in-flight-operations-panel")).not.toBeInTheDocument();

    act(() => {
      requestOpenShellInFlightOperations();
    });

    expect(await screen.findByTestId("shell-in-flight-operations-panel")).toBeInTheDocument();
    expect(screen.getByTestId("shell-in-flight-operation-row")).toHaveTextContent(
      "Structured brief suggestions",
    );
  });
});
