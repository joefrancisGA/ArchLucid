import { act, fireEvent, render, screen } from "@testing-library/react";
import { createElement, useSyncExternalStore } from "react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

const replace = vi.hoisted(() => vi.fn());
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

vi.mock("next/navigation", () => ({
  useRouter: () => ({ push: vi.fn(), replace, back: vi.fn() }),
  usePathname: () => "/governance/findings",
  useSearchParams: () => new URLSearchParams(searchParamsHarness.state.query),
}));

import { GovernanceFindingsQueueSearchField } from "@/components/governance/findings/GovernanceFindingsQueueSearchField";
import { GOVERNANCE_FINDINGS_QUEUE_FACETS_STORAGE_KEY } from "@/lib/governance/governance-findings-queue-facets-storage";

function SearchParamsRerenderHost({ children }: { readonly children: React.ReactNode }) {
  useSyncExternalStore(
    searchParamsHarness.subscribe,
    () => searchParamsHarness.state.query,
    () => "",
  );

  return createElement("div", null, children);
}

describe("GovernanceFindingsQueueSearchField URL sync", () => {
  beforeEach(() => {
    searchParamsHarness.reset();
    replace.mockClear();
    window.localStorage.clear();
    vi.useFakeTimers();
  });

  afterEach(() => {
    vi.useRealTimers();
  });

  it("preserves storage search query when URL has no q param", () => {
    window.localStorage.setItem(
      GOVERNANCE_FINDINGS_QUEUE_FACETS_STORAGE_KEY,
      JSON.stringify({ registerFilter: "open", searchQuery: "phi" }),
    );

    render(<GovernanceFindingsQueueSearchField />, { wrapper: SearchParamsRerenderHost });

    expect(screen.getByTestId("governance-findings-queue-search")).toHaveValue("phi");
  });

  it("follows q= URL changes without a popstate event", () => {
    searchParamsHarness.state.query = "q=network";

    const { rerender } = render(<GovernanceFindingsQueueSearchField />, { wrapper: SearchParamsRerenderHost });

    expect(screen.getByTestId("governance-findings-queue-search")).toHaveValue("network");

    searchParamsHarness.applyQuery("");
    rerender(<GovernanceFindingsQueueSearchField />);

    expect(screen.getByTestId("governance-findings-queue-search")).toHaveValue("");
  });

  it("keeps a typed search when an unrelated filter URL changes during debounce", () => {
    searchParamsHarness.state.query = "q=network&registerFilter=open";
    const { rerender } = render(<GovernanceFindingsQueueSearchField />, { wrapper: SearchParamsRerenderHost });
    const input = screen.getByTestId("governance-findings-queue-search");

    act(() => {
      fireEvent.change(input, { target: { value: "private endpoint" } });
    });
    act(() => searchParamsHarness.applyQuery("q=network&registerFilter=resolved"));
    rerender(<GovernanceFindingsQueueSearchField />);

    expect(input).toHaveValue("private endpoint");
    act(() => vi.advanceTimersByTime(250));

    const href = replace.mock.lastCall?.[0];
    const query = new URL(href, "https://example.test").searchParams;
    expect(query.get("q")).toBe("private endpoint");
    expect(query.get("registerFilter")).toBe("resolved");
  });
});
