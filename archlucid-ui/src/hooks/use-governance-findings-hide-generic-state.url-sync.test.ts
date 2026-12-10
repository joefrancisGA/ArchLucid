import { renderHook, type ReactNode } from "@testing-library/react";
import { createElement } from "react";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { SearchParamsUrlSyncRerenderHost } from "@/testing/search-params-url-sync-harness";

const searchParamsHarness = vi.hoisted(() =>
  globalThis.__archlucidCreateSearchParamsUrlSyncHarness(""),
);

vi.mock("next/navigation", () => ({
  useRouter: () => ({ push: vi.fn(), replace: vi.fn(), back: vi.fn() }),
  usePathname: () => "/governance/findings",
  useSearchParams: () => new URLSearchParams(searchParamsHarness.state.query),
}));

import { useGovernanceFindingsHideGenericState } from "@/hooks/use-governance-findings-hide-generic-state";
import { resetFindingsVisibilitySessionStateForTests } from "@/lib/findings/findings-visibility-preference";

function SearchParamsRerenderHost({ children }: { readonly children: ReactNode }) {
  return createElement(SearchParamsUrlSyncRerenderHost, { harness: searchParamsHarness }, children);
}

describe("GovernanceFindingsQueueClient hideGeneric URL sync", () => {
  beforeEach(() => {
    searchParamsHarness.reset();
    resetFindingsVisibilitySessionStateForTests();
  });

  it("follows hideGeneric URL changes without a popstate event", () => {
    searchParamsHarness.state.query = "hideGeneric=1";

    const { result, rerender } = renderHook(() => useGovernanceFindingsHideGenericState(), {
      wrapper: SearchParamsRerenderHost,
    });

    expect(result.current.hideGenericLowDensity).toBe(true);

    searchParamsHarness.applyQuery("");
    rerender();

    expect(result.current.hideGenericLowDensity).toBe(false);
  });

  it("treats hideGeneric=0 in the URL as off", () => {
    searchParamsHarness.state.query = "hideGeneric=0";

    const { result } = renderHook(() => useGovernanceFindingsHideGenericState(), {
      wrapper: SearchParamsRerenderHost,
    });

    expect(result.current.hideGenericLowDensity).toBe(false);
  });
});
