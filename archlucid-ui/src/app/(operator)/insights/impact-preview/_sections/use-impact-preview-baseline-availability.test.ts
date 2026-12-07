import { renderHook } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

const useAskProjectRunsQuery = vi.fn();

vi.mock("@/hooks/use-ask-project-runs-query", () => ({
  useAskProjectRunsQuery: (...args: unknown[]) => useAskProjectRunsQuery(...args),
}));

import { useImpactPreviewBaselineAvailability } from "./use-impact-preview-baseline-availability";

describe("useImpactPreviewBaselineAvailability", () => {
  it("surfaces query failures instead of reporting zero baselines", () => {
    const refetch = vi.fn();
    useAskProjectRunsQuery.mockReturnValue({
      isPending: false,
      isError: true,
      error: new Error("Network down"),
      data: undefined,
      refetch,
    });

    const { result } = renderHook(() => useImpactPreviewBaselineAvailability());

    expect(result.current.finalizedCount).toBe(0);
    expect(result.current.loadFailure).not.toBeNull();
    expect(result.current.loadFailure?.message).toContain("Network down");

    result.current.retry();
    expect(refetch).toHaveBeenCalledTimes(1);
  });

  it("clears load failure while the query is still pending", () => {
    useAskProjectRunsQuery.mockReturnValue({
      isPending: true,
      isError: true,
      error: new Error("Network down"),
      data: undefined,
      refetch: vi.fn(),
    });

    const { result } = renderHook(() => useImpactPreviewBaselineAvailability());

    expect(result.current.loading).toBe(true);
    expect(result.current.loadFailure).toBeNull();
  });
});