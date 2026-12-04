import { afterEach, describe, expect, it, vi } from "vitest";

import * as http from "@/lib/api/http";
import { BACKGROUND_JOB_STATE } from "@/lib/background-job-state";
import { waitForBackgroundJobTerminal, type BackgroundJobInfo } from "./background-jobs-api";

const jobId = "job-1";
const result = { state: BACKGROUND_JOB_STATE.Succeeded } as BackgroundJobInfo;

describe("waitForBackgroundJobTerminal", () => {
  afterEach(() => {
    vi.restoreAllMocks();
    vi.useRealTimers();
  });

  it("returns a terminal status that arrives within the deadline", async () => {
    vi.spyOn(http, "apiGet").mockResolvedValue(result);

    await expect(waitForBackgroundJobTerminal(jobId, { timeoutMs: 50 })).resolves.toEqual(result);
  });

  it("times out and aborts a status read that has not returned by the deadline", async () => {
    vi.useFakeTimers();
    const buffered = Promise.withResolvers<BackgroundJobInfo>();
    const get = vi.spyOn(http, "apiGet").mockReturnValue(buffered.promise);
    const settled = vi.fn();
    const completion = waitForBackgroundJobTerminal(jobId, { timeoutMs: 50 })
      .then(() => settled("succeeded"), (error: Error) => settled(error.message));

    await vi.advanceTimersByTimeAsync(50);
    const callsAtDeadline = settled.mock.calls.slice();
    buffered.resolve(result);
    await completion;

    expect(callsAtDeadline).toEqual([["Background job job-1 did not complete within 50ms."]]);
    expect(get).toHaveBeenCalledTimes(1);
    expect(get.mock.calls[0]?.[1]?.signal?.aborted).toBe(true);
  });

  it("does not wait an entire polling interval beyond the deadline", async () => {
    vi.useFakeTimers();
    const read = vi.spyOn(http, "apiGet").mockResolvedValue({ state: BACKGROUND_JOB_STATE.Running });
    const settled = vi.fn();
    const completion = waitForBackgroundJobTerminal(jobId, { timeoutMs: 50, pollIntervalMs: 400 })
      .then(() => settled("succeeded"), (error: Error) => settled(error.message));

    await vi.advanceTimersByTimeAsync(50);
    const callsAtDeadline = settled.mock.calls.slice();
    await vi.advanceTimersByTimeAsync(400);
    await completion;

    expect(callsAtDeadline).toEqual([["Background job job-1 did not complete within 50ms."]]);
    expect(read).toHaveBeenCalledTimes(1);
  });

  it("keeps an ordinary transport error distinct from a deadline", async () => {
    const error = new Error("Connection closed");
    vi.spyOn(http, "apiGet").mockRejectedValue(error);

    await expect(waitForBackgroundJobTerminal(jobId)).rejects.toBe(error);
  });
});
