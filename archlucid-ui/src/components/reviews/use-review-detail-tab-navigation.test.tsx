import { act, renderHook } from "@testing-library/react";
import { describe, expect, it } from "vitest";

import {
  ReviewDetailWorkspaceRouteProvider,
  useReviewDetailTabNavigation,
} from "@/components/reviews/use-review-detail-tab-navigation";

describe("useReviewDetailTabNavigation", () => {
  it("clears findingId from the URL when tab context is absent and the destination is overview", () => {
    window.history.replaceState(
      {},
      "",
      "/architecture/reviews/run-abc?reviewTab=findings&findingId=finding-queue-1",
    );

    const { result } = renderHook(() => useReviewDetailTabNavigation());

    act(() => {
      result.current("overview");
    });

    expect(window.location.search).not.toContain("findingId=");
    expect(window.location.search).toContain("reviewTab=overview");
  });

  it("clears workbenchFocus from the URL when tab context is absent and the destination is overview", () => {
    window.history.replaceState(
      {},
      "",
      "/architecture/reviews/run-abc?reviewTab=findings&workbenchFocus=findings",
    );

    const { result } = renderHook(() => useReviewDetailTabNavigation());

    act(() => {
      result.current("overview");
    });

    expect(window.location.search).not.toContain("workbenchFocus=");
    expect(window.location.search).toContain("reviewTab=overview");
  });

  it("clears presenter from the URL when tab context is absent and the destination is overview", () => {
    window.history.replaceState(
      {},
      "",
      "/architecture/reviews/run-abc?reviewTab=findings&presenter=1",
    );

    const { result } = renderHook(() => useReviewDetailTabNavigation());

    act(() => {
      result.current("overview");
    });

    expect(window.location.search).not.toContain("presenter=");
    expect(window.location.search).toContain("reviewTab=overview");
  });

  it("rewrites flat peer URLs onto the nested desk when route context supplies architecture id", () => {
    window.history.replaceState({}, "", "/architecture/reviews/run-abc?reviewTab=overview");

    const wrapper = ({ children }: { children: React.ReactNode }) => (
      <ReviewDetailWorkspaceRouteProvider runId="run-abc" architectureId="architecture-identity-001">
        {children}
      </ReviewDetailWorkspaceRouteProvider>
    );

    const { result } = renderHook(() => useReviewDetailTabNavigation(), { wrapper });

    act(() => {
      result.current("findings");
    });

    expect(window.location.pathname).toBe(
      "/architecture/architectures/architecture-identity-001/reviews/run-abc",
    );
    expect(window.location.search).toContain("reviewTab=findings");
  });

  it("clears legacy diagramFindingId from the URL when tab context is absent and the destination is overview", () => {
    window.history.replaceState(
      {},
      "",
      "/architecture/reviews/run-abc?reviewTab=findings&diagramFindingId=legacy-finding-1",
    );

    const { result } = renderHook(() => useReviewDetailTabNavigation());

    act(() => {
      result.current("overview");
    });

    expect(window.location.search).not.toContain("diagramFindingId=");
    expect(window.location.search).toContain("reviewTab=overview");
  });
});