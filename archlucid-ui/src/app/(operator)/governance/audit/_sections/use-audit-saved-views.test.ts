import { act, renderHook } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import type { OperatorSavedView } from "@/lib/api/operator-saved-views";

import { useAuditSavedViews } from "./use-audit-saved-views";

function view(id: string): OperatorSavedView {
  return {
    id,
    surface: "audit",
    name: id,
    payload: { filters: { actorUserId: id } },
    createdUtc: "2026-11-15T00:00:00Z",
    updatedUtc: "2026-11-15T00:00:00Z",
  };
}

describe("useAuditSavedViews", () => {
  it("restores fields and delegates the search to the shared request coordinator", async () => {
    const runSearchForFilters = vi.fn(async () => {});
    const setActorUserId = vi.fn();
    const setValue = vi.fn();
    const { result } = renderHook(() => useAuditSavedViews({
      currentFilters: vi.fn(),
      auditDatePreset: null,
      advancedAuditFiltersOpen: false,
      runSearchForFilters,
      setEventType: setValue,
      setFromUtc: setValue,
      setToUtc: setValue,
      setCorrelationId: setValue,
      setActorUserId,
      setRunId: setValue,
      setAuditDatePreset: setValue,
      setAdvancedAuditFiltersOpen: setValue,
    }));

    await act(() => result.current.loadAuditSavedView(view("reviewer")));

    expect(setActorUserId).toHaveBeenCalledTimes(1);
    expect(setActorUserId).toHaveBeenCalledWith("reviewer");
    expect(runSearchForFilters).toHaveBeenCalledTimes(1);
    expect(runSearchForFilters).toHaveBeenCalledWith({
      actorUserId: "reviewer", eventType: "", fromUtc: "", toUtc: "", correlationId: "", runId: "",
    });
  });
});
