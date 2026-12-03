import type { ReactNode } from "react";
import { act, cleanup, renderHook } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import { RunSummaryStreamProvider } from "@/components/runs/RunSummaryStreamProvider";
import { useRunSummaryStream } from "@/hooks/useRunSummaryStream";
import { getRunSummary } from "@/lib/api";
import { getRunSummary as getRunSummaryThroughHttp } from "@/lib/api/architecture-runs-read-list";
import type { RunSummary } from "@/types/authority";

vi.mock("@/lib/api", () => ({ getRunSummary: vi.fn() }));

const fetchSummary = vi.mocked(getRunSummary);
const initial: RunSummary = { runId: "review-1", projectId: "p", createdUtc: "2026-08-08T00:00:00Z" };
const terminal = { ...initial, hasGoldenManifest: true };

class TestEventSource extends EventTarget {
  static current: TestEventSource;
  static instances: TestEventSource[] = [];
  onopen: (() => void) | null = null;
  closed = false;

  constructor() {
    super();
    TestEventSource.current = this;
    TestEventSource.instances.push(this);
  }

  close() {
    this.closed = true;
  }

  open() {
    if (!this.closed) {
      this.onopen?.();
    }
  }

  error() {
    if (!this.closed) {
      this.dispatchEvent(new Event("error"));
    }
  }
}

function setHidden(hidden: boolean) {
  vi.spyOn(document, "hidden", "get").mockReturnValue(hidden);
  document.dispatchEvent(new Event("visibilitychange"));
}

function pendingSummary() {
  let resolve!: (value: RunSummary) => void;
  const promise = new Promise<RunSummary>((done) => {
    resolve = done;
  });
  return { promise, resolve };
}

const mountStream = () => renderHook(() =>
  useRunSummaryStream(initial.runId, { enabled: true, initialSummary: initial }),
);

describe("useRunSummaryStream transport lifecycle (TB-2029)", () => {
  beforeEach(() => {
    vi.useFakeTimers();
    TestEventSource.instances = [];
    vi.stubGlobal("EventSource", TestEventSource);
    vi.spyOn(document, "hidden", "get").mockReturnValue(false);
    fetchSummary.mockReset().mockResolvedValue(initial);
  });

  afterEach(() => {
    cleanup();
    vi.restoreAllMocks();
    vi.unstubAllGlobals();
    vi.useRealTimers();
  });

  it("uses one fallback per outage and stops it on native reconnect, even across repeated outages", async () => {
    const { result } = mountStream();
    const stream = TestEventSource.current;
    await act(async () => {
      stream.open();
      await vi.advanceTimersByTimeAsync(6000);
    });
    expect(fetchSummary).not.toHaveBeenCalled();

    await act(async () => {
      stream.error();
      stream.error();
    });
    expect(stream.closed).toBe(false);
    expect(result.current.streamPhase).toBe("poll-fallback");
    expect(fetchSummary).toHaveBeenCalledTimes(1);
    await act(() => vi.advanceTimersByTimeAsync(6000));
    expect(fetchSummary).toHaveBeenCalledTimes(3);

    await act(async () => {
      stream.open();
      await vi.advanceTimersByTimeAsync(6000);
    });
    expect(result.current.sseConnected).toBe(true);
    expect(fetchSummary).toHaveBeenCalledTimes(3);

    await act(async () => stream.error());
    expect(result.current.streamPhase).toBe("poll-fallback");
    expect(fetchSummary).toHaveBeenCalledTimes(4);
  });

  it("shares one transport and one fallback between the review's two consumers", async () => {
    const seed = { ...initial, hasGraphSnapshot: true };
    const { result, rerender } = renderHook(
      ({ retryToken }) => ({
        tracker: useRunSummaryStream(initial.runId, { enabled: true, initialSummary: seed, retryToken }),
        findings: useRunSummaryStream(initial.runId, { enabled: true }),
      }),
      {
        initialProps: { retryToken: 0 },
        wrapper: ({ children }: { children: ReactNode }) => (
          <RunSummaryStreamProvider runId={initial.runId} enabled>
            {children}
          </RunSummaryStreamProvider>
        ),
      },
    );
    expect(TestEventSource.instances).toHaveLength(1);
    expect(result.current.tracker.summary).toBe(seed);
    expect(result.current.findings.summary).toBeNull();

    const stream = TestEventSource.current;
    const withFindings = { ...initial, hasFindingsSnapshot: true };
    fetchSummary.mockResolvedValue(withFindings);
    await act(async () => {
      stream.error();
      await vi.advanceTimersByTimeAsync(3000);
    });
    expect(fetchSummary).toHaveBeenCalledTimes(2);
    expect(result.current.tracker.summary).toBe(withFindings);
    expect(result.current.findings.summary).toBe(withFindings);

    rerender({ retryToken: 1 });
    expect(stream.closed).toBe(true);
    expect(TestEventSource.instances).toHaveLength(2);
    expect(result.current.tracker.streamPhase).toBe("streaming");
    expect(result.current.findings.streamPhase).toBe("streaming");
  });

  it("never overlaps slow fallback reads and discards the old response once SSE is back", async () => {
    const { result } = mountStream();
    const stream = TestEventSource.current;
    const slow = pendingSummary();
    fetchSummary.mockReturnValueOnce(slow.promise);
    await act(async () => {
      stream.open();
      stream.error();
      await vi.advanceTimersByTimeAsync(9000);
    });
    expect(fetchSummary).toHaveBeenCalledTimes(1);
    const signal = fetchSummary.mock.calls[0][1]?.signal;
    expect(signal?.aborted).toBe(false);

    await act(async () => {
      stream.open();
      stream.dispatchEvent(new MessageEvent("status", {
        data: JSON.stringify({ ...initial, hasFindingsSnapshot: true }),
      }));
      slow.resolve(terminal);
      await vi.advanceTimersByTimeAsync(6000);
    });
    expect(signal?.aborted).toBe(true);
    expect(fetchSummary).toHaveBeenCalledTimes(1);
    expect(result.current.summary?.hasFindingsSnapshot).toBe(true);
    expect(result.current.streamPhase).toBe("streaming");
  });

  it("does not probe or poll while hidden and aborts a pending read on hide or unmount", async () => {
    const { unmount } = mountStream();
    const stream = TestEventSource.current;
    const slow = pendingSummary();
    fetchSummary.mockReturnValue(slow.promise);
    await act(async () => {
      setHidden(true);
      stream.error();
      await vi.advanceTimersByTimeAsync(6000);
    });
    expect(fetchSummary).not.toHaveBeenCalled();

    await act(async () => setHidden(false));
    expect(fetchSummary).toHaveBeenCalledTimes(1);
    const hiddenSignal = fetchSummary.mock.calls[0][1]?.signal;
    await act(async () => {
      setHidden(true);
      await vi.advanceTimersByTimeAsync(6000);
    });
    expect(hiddenSignal?.aborted).toBe(true);
    expect(fetchSummary).toHaveBeenCalledTimes(1);

    await act(async () => setHidden(false));
    expect(fetchSummary).toHaveBeenCalledTimes(2);
    const unmountSignal = fetchSummary.mock.calls[1][1]?.signal;
    unmount();
    expect(unmountSignal?.aborted).toBe(true);
    expect(stream.closed).toBe(true);
    await act(async () => {
      slow.resolve(terminal);
      await vi.advanceTimersByTimeAsync(6000);
    });
    expect(fetchSummary).toHaveBeenCalledTimes(2);
  });

  it("leaves a server-sent terminal event on SSE without starting an HTTP poll", async () => {
    const { result } = mountStream();
    const stream = TestEventSource.current;
    await act(async () => {
      stream.open();
      stream.dispatchEvent(new MessageEvent("error", { data: '{"detail":"Run summary not found"}' }));
      stream.dispatchEvent(new MessageEvent("complete", { data: '{"reason":"not-found"}' }));
      await vi.advanceTimersByTimeAsync(6000);
    });
    expect(result.current.streamPhase).toBe("complete");
    expect(stream.closed).toBe(true);
    expect(fetchSummary).not.toHaveBeenCalled();
  });

  it("forwards the abort signal to HTTP and ends fallback on an actual sealed-summary 409", async () => {
    const runId = "6dd31839-8abe-4979-b642-65589e6ba64c";
    const detail = "A verified sealed manifest is required.";
    const fetchHttp = vi.fn<typeof fetch>(async () => new Response(
      JSON.stringify({ title: "Conflict", status: 409, detail }),
      { status: 409, headers: { "Content-Type": "application/problem+json" } },
    ));
    vi.stubGlobal("fetch", fetchHttp);
    fetchSummary.mockImplementation(getRunSummaryThroughHttp);
    const { result } = renderHook(() => useRunSummaryStream(runId, { enabled: true }));
    const stream = TestEventSource.current;
    await act(async () => {
      stream.error();
      await vi.advanceTimersByTimeAsync(6000);
    });

    expect(fetchHttp).toHaveBeenCalledTimes(1);
    expect(fetchHttp.mock.calls[0][0].toString()).toContain(`/v1/authority/reviews/${runId}/summary`);
    expect(fetchHttp.mock.calls[0][1]?.signal).toBe(fetchSummary.mock.calls[0][1]?.signal);
    expect(fetchHttp.mock.calls[0][1]?.signal).toBeInstanceOf(AbortSignal);
    expect(result.current.streamBlockedReason).toBe(detail);
    expect(result.current.streamPhase).toBe("complete");
    expect(stream.closed).toBe(true);
  });

  it("stops both transports when the fallback read reports completion", async () => {
    const { result } = mountStream();
    const stream = TestEventSource.current;
    fetchSummary.mockResolvedValue(terminal);
    await act(async () => {
      stream.error();
      await vi.advanceTimersByTimeAsync(6000);
    });
    expect(fetchSummary).toHaveBeenCalledTimes(1);
    expect(result.current.summary).toEqual(terminal);
    expect(result.current.streamPhase).toBe("complete");
    expect(stream.closed).toBe(true);
  });
});
