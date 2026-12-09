import { renderHook, type ReactNode } from "@testing-library/react";
import { createElement, useSyncExternalStore } from "react";
import { beforeEach, describe, expect, it, vi } from "vitest";

const searchParamsHarness = vi.hoisted(() => {
  const listeners = new Set<() => void>();
  const state = { query: "" };

  return {
    state,
    subscribe(listener: () => void): () => void {
      listeners.add(listener);

      return () => {
        listeners.delete(listener);
      };
    },
    applyQuery(query: string): void {
      state.query = query;

      for (const listener of listeners) {
        listener();
      }
    },
    reset(): void {
      state.query = "";
    },
  };
});

const routerReplaceMock = vi.hoisted(() => vi.fn());

vi.mock("next/navigation", () => ({
  useRouter: () => ({ push: vi.fn(), replace: routerReplaceMock, back: vi.fn() }),
  usePathname: () => "/governance/findings",
  useSearchParams: () => new URLSearchParams(searchParamsHarness.state.query),
}));

vi.mock("@/components/product-line/ProductLineProvider", () => ({
  useProductLine: () => ({ productLine: "architecture" }),
}));

import { useGovernanceFindingsQueueFacets } from "@/app/(operator)/governance/findings/use-governance-findings-queue-facets";
import { EMPTY_FINDINGS_NATURAL_LANGUAGE_FACETS } from "@/lib/findings/findings-natural-language-filter";
import { GOVERNANCE_FINDINGS_QUEUE_FACETS_STORAGE_KEY } from "@/lib/governance/governance-findings-queue-facets-storage";
import { REVIEW_FINDINGS_JOB_VIEW_PARAM } from "@/lib/findings/review-findings-job-view-url";

function SearchParamsRerenderHost({ children }: { readonly children: ReactNode }) {
  useSyncExternalStore(
    searchParamsHarness.subscribe,
    () => searchParamsHarness.state.query,
    () => "",
  );

  return createElement("div", null, children);
}

describe("useGovernanceFindingsQueueFacets URL sync", () => {
  beforeEach(() => {
    searchParamsHarness.reset();
    window.localStorage.clear();
    routerReplaceMock.mockClear();
  });

  it("follows NL facet URL changes without a popstate event", () => {
    searchParamsHarness.state.query = "severity=critical&status=open";

    const { result, rerender } = renderHook(() => useGovernanceFindingsQueueFacets("tenant"), {
      wrapper: SearchParamsRerenderHost,
    });

    expect(result.current.nlFacets).toEqual({
      severity: "critical",
      status: "open",
      titleKeywords: [],
    });

    searchParamsHarness.applyQuery("");
    rerender();

    expect(result.current.nlFacets).toEqual(EMPTY_FINDINGS_NATURAL_LANGUAGE_FACETS);
  });

  it("follows findingJobView URL changes without a popstate event", () => {
    searchParamsHarness.state.query = `${REVIEW_FINDINGS_JOB_VIEW_PARAM}=ready-for-sponsor-packet`;

    const { result, rerender } = renderHook(() => useGovernanceFindingsQueueFacets("tenant"), {
      wrapper: SearchParamsRerenderHost,
    });

    expect(result.current.jobView).toBe("ready-for-sponsor-packet");

    searchParamsHarness.applyQuery("");
    rerender();

    expect(result.current.jobView).toBe("needs-my-decision");
  });

  it("restores storage jobView when findingJobView URL param is cleared", () => {
    window.localStorage.setItem(
      GOVERNANCE_FINDINGS_QUEUE_FACETS_STORAGE_KEY,
      JSON.stringify({ registerFilter: "open", jobView: "ready-for-sponsor-packet" }),
    );

    searchParamsHarness.state.query = `${REVIEW_FINDINGS_JOB_VIEW_PARAM}=deferred`;

    const { result, rerender } = renderHook(() => useGovernanceFindingsQueueFacets("tenant"), {
      wrapper: SearchParamsRerenderHost,
    });

    expect(result.current.jobView).toBe("deferred");

    searchParamsHarness.applyQuery("");
    rerender();

    expect(result.current.jobView).toBe("ready-for-sponsor-packet");
  });

  it("parses title keyword facets from the URL on first render", () => {
    searchParamsHarness.state.query = "title=regional+failover";

    const { result } = renderHook(() => useGovernanceFindingsQueueFacets("tenant"), {
      wrapper: SearchParamsRerenderHost,
    });

    expect(result.current.nlFacets.titleKeywords).toEqual(["regional", "failover"]);
  });

  it("preserves unrelated URL scope when clearing facet filters", () => {
    searchParamsHarness.state.query = "runId=run-1&q=phi&severity=high";

    const { result } = renderHook(() => useGovernanceFindingsQueueFacets("tenant"), {
      wrapper: SearchParamsRerenderHost,
    });

    result.current.clearFacetFilters();

    expect(routerReplaceMock).toHaveBeenLastCalledWith(
      "/governance/findings?runId=run-1&q=phi",
      { scroll: false },
    );
  });
});
