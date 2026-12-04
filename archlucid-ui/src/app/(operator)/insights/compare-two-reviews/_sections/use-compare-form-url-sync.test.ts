import { renderHook, waitFor } from "@testing-library/react";
import { ReadonlyURLSearchParams } from "next/navigation";
import { beforeEach, describe, expect, it, vi } from "vitest";

const useSearchParamsMock = vi.fn<() => ReadonlyURLSearchParams>();

vi.mock("next/navigation", async (importOriginal) => {
  const { extendNextNavigationVitestMock } = await import("@/testing/next-navigation-vitest-mock");

  return extendNextNavigationVitestMock(importOriginal as () => Promise<typeof import("next/navigation")>, {
    useSearchParams: () => useSearchParamsMock(),
  });
});

import { useCompareFormUrlSync } from "./use-compare-form-url-sync";

describe("useCompareFormUrlSync", () => {
  const setLeftRunId = vi.fn();
  const setRightRunId = vi.fn();
  const runCompareForPair = vi.fn().mockResolvedValue(undefined);

  beforeEach(() => {
    vi.clearAllMocks();
    useSearchParamsMock.mockReturnValue(new ReadonlyURLSearchParams());
  });

  it("re-runs auto-compare when URL pair changes after a prior deep link", async () => {
    useSearchParamsMock.mockReturnValue(new ReadonlyURLSearchParams("priorRunId=run-a&laterRunId=run-b"));

    const { rerender } = renderHook(() =>
      useCompareFormUrlSync({ setLeftRunId, setRightRunId, runCompareForPair }),
    );

    await waitFor(() => {
      expect(runCompareForPair).toHaveBeenCalledWith("run-a", "run-b");
    });
    expect(runCompareForPair).toHaveBeenCalledTimes(1);

    useSearchParamsMock.mockReturnValue(new ReadonlyURLSearchParams("priorRunId=run-c&laterRunId=run-d"));
    rerender();

    await waitFor(() => {
      expect(runCompareForPair).toHaveBeenCalledWith("run-c", "run-d");
    });
    expect(runCompareForPair).toHaveBeenCalledTimes(2);
  });

  it("does not auto-compare the same review pair on unrelated query changes", () => {
    useSearchParamsMock.mockReturnValue(new ReadonlyURLSearchParams("priorRunId=run-a&laterRunId=run-b"));
    const { rerender } = renderHook(() =>
      useCompareFormUrlSync({ setLeftRunId, setRightRunId, runCompareForPair }),
    );
    expect(runCompareForPair).toHaveBeenCalledExactlyOnceWith("run-a", "run-b");

    useSearchParamsMock.mockReturnValue(
      new ReadonlyURLSearchParams("priorRunId=run-a&laterRunId=run-b&panel=evidence"),
    );
    rerender();

    expect(runCompareForPair).toHaveBeenCalledExactlyOnceWith("run-a", "run-b");
  });

  it("clears picker run ids when compare URL params are removed", () => {
    useSearchParamsMock.mockReturnValue(new ReadonlyURLSearchParams("priorRunId=run-a&laterRunId=run-b"));

    const { rerender } = renderHook(() =>
      useCompareFormUrlSync({ setLeftRunId, setRightRunId, runCompareForPair }),
    );

    expect(setLeftRunId).toHaveBeenCalledWith("run-a");
    expect(setRightRunId).toHaveBeenCalledWith("run-b");

    vi.clearAllMocks();
    useSearchParamsMock.mockReturnValue(new ReadonlyURLSearchParams());
    rerender();

    expect(setLeftRunId).toHaveBeenCalledWith("");
    expect(setRightRunId).toHaveBeenCalledWith("");
  });
});
