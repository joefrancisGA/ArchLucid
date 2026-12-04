import { describe, expect, it, vi } from "vitest";

import {
  notifyFinalizeReadinessRefresh,
  subscribeFinalizeReadinessRefresh,
} from "@/lib/review-quality/finalize-readiness-refresh-notify";

describe("finalize-readiness-refresh-notify", () => {
  it("notifies subscribers scoped to the same run id", () => {
    const listener = vi.fn();

    subscribeFinalizeReadinessRefresh("run-123", listener);
    notifyFinalizeReadinessRefresh("run-123");
    notifyFinalizeReadinessRefresh("run-456");

    expect(listener).toHaveBeenCalledTimes(1);
  });

  it("unsubscribes only the departing listener from readiness refreshes", () => {
    const runId = "readiness-unsubscribe-run";
    const departing = vi.fn();
    const retained = vi.fn();
    const unsubscribeDeparting = subscribeFinalizeReadinessRefresh(runId, departing);
    const unsubscribeRetained = subscribeFinalizeReadinessRefresh(runId, retained);

    try {
      notifyFinalizeReadinessRefresh(runId);
      unsubscribeDeparting();
      notifyFinalizeReadinessRefresh(runId);

      expect(departing).toHaveBeenCalledTimes(1);
      expect(retained).toHaveBeenCalledTimes(2);
    } finally {
      unsubscribeDeparting();
      unsubscribeRetained();
    }
  });
});
