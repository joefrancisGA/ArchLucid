import { act, fireEvent, renderHook, waitFor, type ReactNode } from "@testing-library/react";
import { createElement, useSyncExternalStore } from "react";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { notifyExternalStoreListeners } from "@/testing/search-params-url-sync-harness";

const wizardModeSearchParamsHarness = vi.hoisted(() => {
  const listeners = new Set<() => void>();
  const state = { query: "", windowQuery: null as string | null };

  return {
    state,
    subscribe(listener: () => void): () => void {
      listeners.add(listener);

      return () => {
        listeners.delete(listener);
      };
    },
    applyHref(href: string): void {
      try {
        const url = new URL(href, "http://localhost/");
        state.query = url.search.startsWith("?") ? url.search.slice(1) : url.search;
      } catch {
        const qIndex = href.indexOf("?");
        state.query = qIndex >= 0 ? href.slice(qIndex + 1) : "";
      }

      state.windowQuery = state.query;

      notifyExternalStoreListeners(listeners);
    },
    applySearchParamsQuery(query: string): void {
      state.query = query;

      notifyExternalStoreListeners(listeners);
    },
    setWindowLocationSearch(query: string): void {
      state.windowQuery = query;
    },
    readWindowLocationSearch(): string {
      return state.windowQuery ?? state.query;
    },
    reset(): void {
      state.query = "";
      state.windowQuery = null;
    },
  };
});

vi.mock("@/lib/navigation/replace-if-href-changed", async (importOriginal) => {
  const actual = await importOriginal<typeof import("@/lib/navigation/replace-if-href-changed")>();

  return {
    ...actual,
    readWindowLocationSearch: () => wizardModeSearchParamsHarness.readWindowLocationSearch(),
    commitHrefIfChanged: (href: string, _options?: { readonly notify?: boolean }) => {
      wizardModeSearchParamsHarness.applyHref(href);

      return true;
    },
  };
});

vi.mock("next/navigation", () => ({
  usePathname: () => "/architecture/reviews/new",
  useSearchParams: () => new URLSearchParams(wizardModeSearchParamsHarness.state.query),
}));

vi.mock("@/hooks/use-new-run-wizard-committed-probe-query", () => ({
  useNewRunWizardCommittedProbeQuery: vi.fn(() => ({
    isPending: false,
    isSuccess: false,
    isError: false,
    data: undefined,
  })),
}));

import { useNewRunWizardCommittedProbeQuery } from "@/hooks/use-new-run-wizard-committed-probe-query";

import { useNewRunWizardMode } from "./use-new-run-wizard-mode";
import { WIZARD_MODE_STORAGE_KEY } from "./new-run-wizard-steps";

function WizardModeSearchParamsRerenderHost({ children }: { readonly children: ReactNode }) {
  useSyncExternalStore(
    wizardModeSearchParamsHarness.subscribe,
    () => wizardModeSearchParamsHarness.state.query,
    () => "",
  );

  return createElement("div", null, children);
}

describe("useNewRunWizardMode", () => {
  beforeEach(() => {
    wizardModeSearchParamsHarness.reset();
    window.localStorage.clear();
    vi.mocked(useNewRunWizardCommittedProbeQuery).mockReturnValue({
      isPending: false,
      isSuccess: false,
      isError: false,
      data: undefined,
    } as ReturnType<typeof useNewRunWizardCommittedProbeQuery>);
  });

  it("follows mode= URL changes without a popstate event", () => {
    wizardModeSearchParamsHarness.state.query = "mode=quick";

    const { result, rerender } = renderHook(() => useNewRunWizardMode(false), {
      wrapper: WizardModeSearchParamsRerenderHost,
    });

    expect(result.current.wizardMode).toBe("quick");

    wizardModeSearchParamsHarness.applyHref("/architecture/reviews/new?mode=full");
    rerender();

    expect(result.current.wizardMode).toBe("full");
    expect(window.localStorage.getItem(WIZARD_MODE_STORAGE_KEY)).toBe("full");
    expect(wizardModeSearchParamsHarness.state.query).toContain("mode=full");
  });

  it("writes wizard mode from useSearchParams when window.location.search lags after soft navigation", () => {
    wizardModeSearchParamsHarness.applySearchParamsQuery("");
    wizardModeSearchParamsHarness.setWindowLocationSearch("staleToolbar=old");

    const { result } = renderHook(() => useNewRunWizardMode(false), {
      wrapper: WizardModeSearchParamsRerenderHost,
    });

    act(() => {
      result.current.persistWizardMode("full");
    });

    expect(wizardModeSearchParamsHarness.state.query).toContain("mode=full");
    expect(wizardModeSearchParamsHarness.state.query).not.toContain("staleToolbar");
  });

  it("keeps wizard mode from useSearchParams when popstate reads lagging window.location.search", () => {
    wizardModeSearchParamsHarness.applySearchParamsQuery("");
    wizardModeSearchParamsHarness.setWindowLocationSearch("mode=full");

    const { result } = renderHook(() => useNewRunWizardMode(false), {
      wrapper: WizardModeSearchParamsRerenderHost,
    });

    expect(result.current.wizardMode).toBe("quick");

    fireEvent(window, new PopStateEvent("popstate"));

    expect(result.current.wizardMode).toBe("quick");
  });

  it("surfaces committed-manifest probe failure without claiming no finalized reviews exist", () => {
    vi.mocked(useNewRunWizardCommittedProbeQuery).mockReturnValue({
      isPending: false,
      isSuccess: false,
      isError: true,
      data: undefined,
    } as ReturnType<typeof useNewRunWizardCommittedProbeQuery>);

    const { result } = renderHook(() => useNewRunWizardMode(false), {
      wrapper: WizardModeSearchParamsRerenderHost,
    });

    expect(result.current.wizardMode).toBe("quick");
    expect(result.current.committedManifestProbeFailed).toBe(true);
  });
  it("keeps stored full mode when the URL omits mode on first mount", () => {
    window.localStorage.setItem(WIZARD_MODE_STORAGE_KEY, "full");
    wizardModeSearchParamsHarness.state.query = "";

    const { result } = renderHook(() => useNewRunWizardMode(false), {
      wrapper: WizardModeSearchParamsRerenderHost,
    });

    expect(result.current.wizardMode).toBe("full");
  });


  it("keeps full wizard mode when mode= is cleared on path=detailed", () => {
    wizardModeSearchParamsHarness.state.query = "path=detailed&mode=full";

    const { result, rerender } = renderHook(() => useNewRunWizardMode(false), {
      wrapper: WizardModeSearchParamsRerenderHost,
    });

    expect(result.current.wizardMode).toBe("full");

    wizardModeSearchParamsHarness.applySearchParamsQuery("path=detailed");
    rerender();

    expect(result.current.wizardMode).toBe("full");
  });
  it("resets wizard mode when mode= is cleared without a popstate event", () => {
    wizardModeSearchParamsHarness.state.query = "mode=full";

    const { result, rerender } = renderHook(() => useNewRunWizardMode(false), {
      wrapper: WizardModeSearchParamsRerenderHost,
    });

    expect(result.current.wizardMode).toBe("full");

    wizardModeSearchParamsHarness.applySearchParamsQuery("");
    rerender();

    expect(result.current.wizardMode).toBe("quick");
  });


  it("re-applies committed-manifest probe after transient mode=full URL is cleared", async () => {
    let probeState: "pending" | "success" = "pending";

    vi.mocked(useNewRunWizardCommittedProbeQuery).mockImplementation(() => {
      if (probeState === "pending") {
        return {
          isPending: true,
          isSuccess: false,
          isError: false,
          data: undefined,
        } as ReturnType<typeof useNewRunWizardCommittedProbeQuery>;
      }

      return {
        isPending: false,
        isSuccess: true,
        isError: false,
        data: { hasCommittedManifest: true, latestCommittedRunId: "run-1", latestRunId: "run-1" },
      } as ReturnType<typeof useNewRunWizardCommittedProbeQuery>;
    });

    wizardModeSearchParamsHarness.state.query = "mode=full";

    const { result, rerender } = renderHook(() => useNewRunWizardMode(false), {
      wrapper: WizardModeSearchParamsRerenderHost,
    });

    expect(result.current.wizardMode).toBe("full");

    wizardModeSearchParamsHarness.applySearchParamsQuery("");
    probeState = "success";
    rerender();

    await waitFor(() => {
      expect(result.current.wizardMode).toBe("full");
    });
  });

});
