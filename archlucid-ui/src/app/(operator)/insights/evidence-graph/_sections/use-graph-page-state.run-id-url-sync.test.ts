import { act, renderHook } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

const router = vi.hoisted(() => ({ replace: vi.fn(), push: vi.fn() }));
const searchParamsState = vi.hoisted(() => ({
  params: new URLSearchParams(),
}));

vi.mock("next/navigation", () => ({
  useRouter: () => router,
  usePathname: () => "/insights/evidence-graph",
  useSearchParams: () => searchParamsState.params,
}));

vi.mock("@/lib/demo-ui-env", () => ({
  isBuyerPolishedOperatorShellEnv: () => false,
}));

vi.mock("@/hooks/useProductionDeskChrome", () => ({
  useProductionEvalChrome: () => false,
}));

vi.mock("@/components/WorkspaceModeProvider", () => ({
  useWorkspaceMode: () => ({ isWorkingMode: false, mounted: true }),
}));

vi.mock("@/hooks/use-working-insights-architecture-bind", () => ({
  useWorkingInsightsArchitectureBind: () => ({
    bindPending: false,
    showArchitectureDeskEmpty: false,
    bindResult: null,
  }),
}));

vi.mock("@/lib/api", () => ({
  getRunDetail: vi.fn().mockResolvedValue({ data: {} }),
}));

vi.mock("./use-graph-page-url-state", () => ({
  useGraphPageUrlState: () => ({ urlRunId: "", urlGraphNodeId: null }),
}));

vi.mock("./use-graph-page-fetch", () => ({
  useGraphPageFetch: () => ({
    graph: null,
    setGraph: vi.fn(),
    loading: false,
    loadFailure: null,
    malformedMessage: null,
    architectureGraphNote: null,
    performGraphLoad: vi.fn(),
  }),
}));

vi.mock("./use-graph-page-effective-graph", () => ({
  useGraphPageEffectiveGraph: () => ({
    effectiveGraph: null,
    sampleGraphActive: false,
    demoUi: false,
    defaultSelectedGraphNodeId: null,
    setGraph: vi.fn(),
  }),
}));

vi.mock("./use-graph-page-saved-views", () => ({
  useGraphPageSavedViews: () => ({
    showSavedViews: false,
    getGraphSavedViewPayload: vi.fn(),
    loadGraphSavedView: vi.fn(),
  }),
}));

vi.mock("@/lib/operator/operator-response-guards", () => ({
  coerceRunDetail: () => ({ ok: false }),
}));

import { useGraphPageState } from "./use-graph-page-state";

describe("useGraphPageState runId URL sync", () => {
  beforeEach(() => {
    vi.useFakeTimers();
    searchParamsState.params = new URLSearchParams();
    router.replace.mockClear();
    Object.defineProperty(window, "location", {
      configurable: true,
      value: { pathname: "/insights/evidence-graph", search: "" },
    });
  });

  afterEach(() => {
    vi.useRealTimers();
  });

  it("writes picker runId into the query string when the URL started without runId", () => {
    const { result } = renderHook(() => useGraphPageState());

    act(() => {
      result.current.handleRunIdChange("picked-review-id");
    });

    act(() => {
      vi.advanceTimersByTime(250);
    });

    expect(router.replace).toHaveBeenCalledWith(
      expect.stringContaining("runId=picked-review-id"),
      expect.objectContaining({ scroll: false }),
    );
  });
});