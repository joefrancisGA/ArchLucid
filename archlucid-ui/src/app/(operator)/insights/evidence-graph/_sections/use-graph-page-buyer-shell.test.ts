import { renderHook } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import type { GraphViewModel } from "@/types/graph";
import { useGraphPageBuyerShell } from "./use-graph-page-buyer-shell";

vi.mock("@/lib/demo-ui-env", () => ({
  isBuyerPolishedOperatorShellEnv: () => true,
}));

const baseInput = {
  runId: "review-1",
  graphLoadRequested: true,
  effectiveGraph: null as GraphViewModel | null,
  loading: false,
  loadFailure: {
    message: "Graph unavailable",
    problem: null,
    correlationId: null,
    httpStatus: 503,
    retryAfterSeconds: null,
  },
  malformedMessage: null,
  reviewsListLoadError: false,
  reviewListAvailability: {
    loadError: false,
    loading: false,
    packageCount: 0,
    usingSyntheticSample: false,
  },
  demoUi: false,
  mode: "provenance-full" as const,
  setMode: vi.fn(),
  graphInteractiveReady: false,
  presentationView: "graph" as const,
};

describe("useGraphPageBuyerShell", () => {
  it("shows graph load failure when the review list is also in error", () => {
    const { result } = renderHook(() =>
      useGraphPageBuyerShell({
        ...baseInput,
        reviewsListLoadError: true,
        reviewListAvailability: { ...baseInput.reviewListAvailability, loadError: true },
      }),
    );

    expect(result.current.showLoadFailureAlert).toBe(true);
  });

  it("hides graph load failure when no run is selected and load was not requested", () => {
    const { result } = renderHook(() =>
      useGraphPageBuyerShell({
        ...baseInput,
        runId: "",
        graphLoadRequested: false,
        loadFailure: baseInput.loadFailure,
      }),
    );

    expect(result.current.showLoadFailureAlert).toBe(false);
  });
});