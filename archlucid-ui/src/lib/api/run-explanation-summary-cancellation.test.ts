import { afterEach, describe, expect, it, vi } from "vitest";

import { getRunExplanationSummary } from "./architecture-runs-read-detail-artifacts";

describe("getRunExplanationSummary cancellation", () => {
  afterEach(() => vi.unstubAllGlobals());

  it("does not fetch when the caller has already cancelled", async () => {
    const fetchMock = vi.fn().mockResolvedValue(Response.json({ traces: [] }));
    vi.stubGlobal("fetch", fetchMock);
    const controller = new AbortController();
    controller.abort();

    await expect(getRunExplanationSummary("review-a", { signal: controller.signal }))
      .rejects.toBe(controller.signal.reason);
    expect(fetchMock).not.toHaveBeenCalled();
  });

  it("passes the signal to fetch and preserves the cancellation reason", async () => {
    const fetchMock = vi.fn<typeof fetch>().mockImplementation((_url, init) =>
      new Promise((_resolve, reject) => {
        const signal = init?.signal;
        signal?.addEventListener("abort", () => reject(signal.reason), { once: true });
      }),
    );
    vi.stubGlobal("fetch", fetchMock);
    const controller = new AbortController();
    const result = getRunExplanationSummary("review-a", { signal: controller.signal });

    await vi.waitFor(() => expect(fetchMock).toHaveBeenCalledWith(
      expect.stringContaining("/v1/explain/runs/review-a/aggregate"),
      expect.objectContaining({ signal: controller.signal }),
    ));
    controller.abort();

    await expect(result).rejects.toBe(controller.signal.reason);
  });

  it("does not return a result delivered after cancellation", async () => {
    const response = Promise.withResolvers<Response>();
    const fetchMock = vi.fn<typeof fetch>().mockReturnValue(response.promise);
    vi.stubGlobal("fetch", fetchMock);
    const controller = new AbortController();
    const result = getRunExplanationSummary("review-a", { signal: controller.signal });

    await vi.waitFor(() => expect(fetchMock).toHaveBeenCalledOnce());
    controller.abort();
    response.resolve(Response.json({ traces: [] }));

    await expect(result).rejects.toBe(controller.signal.reason);
  });
});
