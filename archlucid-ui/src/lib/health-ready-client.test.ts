import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import {
  fetchHealthReadySummaryCached,
  invalidateHealthReadySummaryCache,
} from "@/lib/health-ready-client";
import { resetOperatorQueryClientForTests } from "@/lib/query/operator-query-client";

vi.mock("@/lib/fetch-health-ready", () => ({
  fetchHealthReadyReport: vi.fn(async () => ({
    httpOk: true,
    summary: { status: "Healthy", entries: [] },
  })),
}));

import { fetchHealthReadyReport } from "@/lib/fetch-health-ready";

describe("fetchHealthReadySummaryCached", () => {
  beforeEach(async () => {
    resetOperatorQueryClientForTests();
    await invalidateHealthReadySummaryCache();
  });

  afterEach(() => {
    vi.clearAllMocks();
  });

  it("dedupes concurrent reads into one upstream call", async () => {
    const [first, second] = await Promise.all([
      fetchHealthReadySummaryCached(),
      fetchHealthReadySummaryCached(),
    ]);

    expect(first).toEqual({ status: "Healthy", entries: [] });
    expect(second).toEqual(first);
    expect(fetchHealthReadyReport).toHaveBeenCalledTimes(1);
  });

  it("does not treat a diagnostic HTTP 503 report as a cached successful read", async () => {
    vi.mocked(fetchHealthReadyReport).mockResolvedValueOnce({
      httpOk: false,
      summary: { status: "Unhealthy", entries: [] },
    });

    await expect(fetchHealthReadySummaryCached()).resolves.toBeNull();
    await expect(fetchHealthReadySummaryCached()).resolves.toBeNull();
    expect(fetchHealthReadyReport).toHaveBeenCalledTimes(1);
  });

  it("refetches when force is true", async () => {
    await fetchHealthReadySummaryCached();
    await fetchHealthReadySummaryCached({ force: true });

    expect(fetchHealthReadyReport).toHaveBeenCalledTimes(2);
  });
});
