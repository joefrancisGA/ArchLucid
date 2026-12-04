import { renderHook } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

const searchParamsState = vi.hoisted(() => ({
  params: new URLSearchParams(),
}));

vi.mock("next/navigation", () => ({
  useSearchParams: () => searchParamsState.params,
}));

vi.mock("@/hooks/useProductionDeskChrome", () => ({
  useProductionEvalChrome: () => false,
}));

vi.mock("@/components/WorkspaceModeProvider", () => ({
  useWorkspaceMode: () => ({ isWorkingMode: false, mounted: true }),
}));

import { useGraphPageUrlState } from "./use-graph-page-url-state";
import { EVIDENCE_TRAIL_HELP_FINDING_GRAPH_ACTION } from "@/lib/evidence-trail-help-guide-content";
import { SHOWCASE_STATIC_DEMO_RUN_ID } from "@/lib/showcase-static-demo";

describe("useGraphPageUrlState", () => {
  beforeEach(() => {
    searchParamsState.params = new URLSearchParams();
  });

  it("opens the documented sample finding in the graph even when the default is trace", () => {
    const target = new URL(EVIDENCE_TRAIL_HELP_FINDING_GRAPH_ACTION.href, "https://example.test");
    expect(target.pathname).toBe("/insights/evidence-graph");
    searchParamsState.params = target.searchParams;
    const setters = {
      setRunId: vi.fn(),
      setGraphLoadRequested: vi.fn(),
      setPresentationView: vi.fn(),
      setMode: vi.fn(),
      setTypeFilter: vi.fn(),
      setDepth: vi.fn(),
      setNodeId: vi.fn(),
      setDecisionId: vi.fn(),
    };
    const { result } = renderHook(() => useGraphPageUrlState(setters));

    expect(setters.setRunId).toHaveBeenCalledWith(SHOWCASE_STATIC_DEMO_RUN_ID);
    expect(setters.setGraphLoadRequested).toHaveBeenCalledWith(true);
    expect(setters.setPresentationView).toHaveBeenCalledWith("graph");
    expect(setters.setMode).toHaveBeenCalledWith("provenance-full");
    expect(result.current.urlGraphNodeId).toBe("n-phi");
  });

  it("clears local runId when runId is removed from the URL", () => {
    searchParamsState.params = new URLSearchParams("runId=run-a");
    const setRunId = vi.fn();
    const setGraphLoadRequested = vi.fn();

    const { rerender } = renderHook(() =>
      useGraphPageUrlState({
        setRunId,
        setGraphLoadRequested,
        setPresentationView: vi.fn(),
        setMode: vi.fn(),
        setTypeFilter: vi.fn(),
        setDepth: vi.fn(),
        setNodeId: vi.fn(),
        setDecisionId: vi.fn(),
      }),
    );

    expect(setRunId).toHaveBeenCalledWith("run-a");
    expect(setGraphLoadRequested).toHaveBeenCalledWith(true);

    setRunId.mockClear();
    setGraphLoadRequested.mockClear();
    searchParamsState.params = new URLSearchParams();
    rerender();

    expect(setRunId).toHaveBeenCalledWith("");
    expect(setGraphLoadRequested).toHaveBeenCalledWith(false);
  });
});
