import { act, cleanup, renderHook } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import {
  SHELL_IN_FLIGHT_POLL_MS,
  SHELL_IN_FLIGHT_TERMINAL_HOLD_MS,
  useShellInFlightOperations,
} from "@/hooks/use-shell-in-flight-operations";
import { getOperation } from "@/lib/api/operations-api";
import {
  getInFlightOperations,
  removeInFlightOperation,
  resetInFlightOperationsForTests,
  trackInFlightOperation,
} from "@/lib/operations/in-flight-operations-store";
import type { OperationDetail, OperationState } from "@/lib/operations/operation-state";

vi.mock("next/navigation", () => ({ usePathname: () => "/architecture/reviews/retry-run" }));
vi.mock("sonner", () => ({ toast: { success: vi.fn(), message: vi.fn() } }));
vi.mock("@/lib/toast", () => ({ showMutationSonnerError: vi.fn() }));
vi.mock("@/lib/api/operations-api", () => ({ getOperation: vi.fn() }));
vi.mock("@/lib/api-request-error", () => ({ isApiRequestError: () => false }));
vi.mock("@/lib/operator/operator-scope-storage", () => ({
  ARCHLUCID_OPERATOR_SCOPE_CHANGED_EVENT: "test:scope-change",
  getEffectiveBrowserProxyScopeHeaders: () => ({}),
}));
vi.mock("@/lib/operations/advisory-draft-in-flight", () => ({ advisoryDraftDetailHref: () => "/draft" }));
vi.mock("@/lib/operations/advisory-draft-operation-missing", () => ({
  advisoryDraftOperationMissingMessage: () => "Draft expired",
  isAdvisoryDraftOperationMissingError: () => false,
}));
vi.mock("@/lib/operations/operation-location", () => ({
  resolveOperationDetailHref: (href: string) => href,
}));
vi.mock("@/lib/architecture/architecture-routes", () => ({
  resolveArchitectureReviewHref: (runId: string) => `/architecture/reviews/${runId}`,
}));
vi.mock("@/lib/review-pipeline-completion-notify-dedupe", () => ({
  markReviewPipelineCompletionNotified: vi.fn(),
}));

const operationId = "run:retry-run";
const detail = (state: OperationState): OperationDetail => ({
  operationId,
  state,
  stepLabel: state,
  heartbeatUtc: new Date().toISOString(),
  resultRef: null,
});

function trackAttempt(startedAtMs: number) {
  trackInFlightOperation({
    operationId,
    title: "Architecture review analysis",
    href: "/architecture/reviews/retry-run",
    runId: "retry-run",
    startedAtMs,
  });
}

function restartAttempt() {
  removeInFlightOperation(operationId);
  trackAttempt(Date.now());
}

describe("shell operation polling across an Authority Re-run", () => {
  beforeEach(() => {
    vi.useFakeTimers();
    resetInFlightOperationsForTests();
    vi.mocked(getOperation).mockReset();
    vi.mocked(getOperation).mockImplementation(async () => detail("Running"));
  });

  afterEach(() => {
    cleanup();
    resetInFlightOperationsForTests();
    vi.useRealTimers();
  });

  it("keeps the current cancellable attempt when the previous terminal timer expires", async () => {
    trackAttempt(Date.now() - 60_000);
    vi.mocked(getOperation).mockResolvedValueOnce(detail("Failed"));
    renderHook(() => useShellInFlightOperations());
    await act(async () => { await vi.advanceTimersByTimeAsync(1); });
    expect(getInFlightOperations()[0]?.state).toBe("Failed");

    act(restartAttempt);
    await act(async () => { await vi.advanceTimersByTimeAsync(SHELL_IN_FLIGHT_TERMINAL_HOLD_MS); });

    expect(getInFlightOperations()).toHaveLength(1);
    expect(getInFlightOperations()[0]).toMatchObject({ operationId, state: "Running" });
  });

  it("ignores a terminal response that began before the current attempt", async () => {
    let deliverPrevious!: (value: OperationDetail) => void;
    const previousPoll = new Promise<OperationDetail>((resolve) => { deliverPrevious = resolve; });
    trackAttempt(Date.now() - 60_000);
    vi.mocked(getOperation).mockReturnValueOnce(previousPoll);
    renderHook(() => useShellInFlightOperations());
    expect(getOperation).toHaveBeenCalledTimes(1);

    act(restartAttempt);
    await act(async () => { deliverPrevious(detail("Failed")); });

    expect(getInFlightOperations()[0]).toMatchObject({ operationId, state: "Pending" });
    await act(async () => { await vi.advanceTimersByTimeAsync(SHELL_IN_FLIGHT_POLL_MS); });
    expect(getInFlightOperations()[0]?.state).toBe("Running");
  });

  it("still removes a terminal operation when the tracked attempt has not changed", async () => {
    trackAttempt(Date.now() - 60_000);
    vi.mocked(getOperation).mockResolvedValueOnce(detail("Failed"));
    renderHook(() => useShellInFlightOperations());
    await act(async () => { await vi.advanceTimersByTimeAsync(1); });
    expect(getInFlightOperations()[0]?.state).toBe("Failed");

    await act(async () => { await vi.advanceTimersByTimeAsync(SHELL_IN_FLIGHT_TERMINAL_HOLD_MS); });
    expect(getInFlightOperations()).toHaveLength(0);
  });
});
