import { act, renderHook, waitFor } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { fetchProductLearningDashboard } from "@/lib/api";
import type { ProductLearningDashboardBundle } from "@/types/product-learning";

import { useProductLearningPage } from "./use-product-learning-page";

const nav = vi.hoisted(() => ({
  current: new URLSearchParams("range=30d"),
  router: { replace: vi.fn() },
}));

vi.mock("next/navigation", () => ({
  usePathname: () => "/internal/product-learning",
  useRouter: () => nav.router,
  useSearchParams: () => nav.current,
}));
vi.mock("@/lib/api", () => ({ fetchProductLearningDashboard: vi.fn() }));

function deferred<T>() {
  let resolve!: (value: T) => void;
  let reject!: (error: unknown) => void;
  const promise = new Promise<T>((res, rej) => {
    resolve = res;
    reject = rej;
  });
  return { promise, resolve, reject };
}

function bundle(totalSignalsInScope: number): ProductLearningDashboardBundle {
  const generatedUtc = "2026-12-03T00:00:00.000Z";
  return {
    summary: {
      generatedUtc,
      tenantId: "tenant",
      workspaceId: "workspace",
      projectId: "project",
      totalSignalsInScope,
      distinctRunsTouched: 0,
      topAggregateCount: 0,
      artifactTrendCount: 0,
      improvementOpportunityCount: 0,
      triageQueueItemCount: 0,
      summaryNotes: [],
    },
    opportunities: { generatedUtc, opportunities: [] },
    trends: { generatedUtc, trends: [] },
    triage: { generatedUtc, items: [] },
  };
}

describe("product-learning range changes", () => {
  it.each(["success", "failure"] as const)("ignores a stale %s after the current range loads", async (outcome) => {
    nav.current = new URLSearchParams("range=30d");
    const fetchDashboard = vi.mocked(fetchProductLearningDashboard);
    fetchDashboard.mockReset();
    const older = deferred<ProductLearningDashboardBundle>();
    const newer = deferred<ProductLearningDashboardBundle>();
    fetchDashboard.mockReturnValueOnce(older.promise).mockReturnValueOnce(newer.promise);

    const { result, rerender } = renderHook(() => useProductLearningPage({ initialBundle: null, initialFailure: null }));
    await waitFor(() => expect(fetchDashboard).toHaveBeenCalledTimes(1));
    nav.current = new URLSearchParams("range=7d");
    rerender();
    await waitFor(() => expect(fetchDashboard).toHaveBeenCalledTimes(2));

    const currentBundle = bundle(7);
    await act(async () => newer.resolve(currentBundle));
    expect(result.current.bundle).toBe(currentBundle);

    await act(async () => {
      if (outcome === "success") older.resolve(bundle(30));
      else older.reject(new Error("Late request failed"));
    });

    expect(result.current.range).toBe("7d");
    expect(result.current.bundle).toBe(currentBundle);
    expect(result.current.failure).toBeNull();
    expect(result.current.loading).toBe(false);
  });
});
