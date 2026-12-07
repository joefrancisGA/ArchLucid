import { renderHook } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";

import { useReviewDetailWorkspaceSelection } from "@/components/reviews/use-review-detail-workspace-selection";
import * as reviewDetailWorkspaceTabs from "@/lib/review-detail-workspace-tabs";

describe("useReviewDetailWorkspaceSelection", () => {
  afterEach(() => {
    window.history.replaceState({}, "", "/");
    vi.restoreAllMocks();
  });

  it("onFindingIdChange only writes findingId (not stale workbenchFocus from searchParams)", () => {
    const writeFindingSpy = vi.spyOn(reviewDetailWorkspaceTabs, "writeReviewDetailFindingIdToUrl");
    const writeTabSpy = vi.spyOn(reviewDetailWorkspaceTabs, "writeReviewDetailTabToUrl");

    const { result } = renderHook(() =>
      useReviewDetailWorkspaceSelection({
        activeTab: "overview",
        initialFindingId: "stale-missing",
        workbenchFocusColumn: "findings",
        runId: "run-abc",
        parentArchitectureId: "architecture-identity-001",
      }),
    );

    result.current.onFindingIdChange(null);

    expect(writeFindingSpy).toHaveBeenCalledTimes(1);
    expect(writeFindingSpy).toHaveBeenCalledWith(null, {
      runId: "run-abc",
      architectureId: "architecture-identity-001",
    });
    expect(writeTabSpy).not.toHaveBeenCalled();
  });

  it("onFocusColumnChange passes desk context for nested-desk URL upgrades", () => {
    const writeTabSpy = vi.spyOn(reviewDetailWorkspaceTabs, "writeReviewDetailTabToUrl");

    const { result } = renderHook(() =>
      useReviewDetailWorkspaceSelection({
        activeTab: "findings",
        initialFindingId: null,
        workbenchFocusColumn: null,
        runId: "run-abc",
        parentArchitectureId: "architecture-identity-001",
      }),
    );

    result.current.onFocusColumnChange("evidence");

    expect(writeTabSpy).toHaveBeenCalledWith("findings", {
      workbenchFocus: "evidence",
      runId: "run-abc",
      architectureId: "architecture-identity-001",
    });
  });
});
