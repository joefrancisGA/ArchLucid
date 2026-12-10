import { fireEvent, renderHook, type ReactNode, waitFor } from "@testing-library/react";
import { createElement, useSyncExternalStore } from "react";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { notifyExternalStoreListeners } from "@/testing/search-params-url-sync-harness";

const wizardSearchParamsHarness = vi.hoisted(() => {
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
    readWindowLocationSearch: () => wizardSearchParamsHarness.readWindowLocationSearch(),
    commitHrefIfChanged: (href: string, _options?: { readonly notify?: boolean }) => {
      wizardSearchParamsHarness.applyHref(href);

      return true;
    },
  };
});

vi.mock("next/navigation", () => ({
  usePathname: () => "/architecture/reviews/new",
  useSearchParams: () => new URLSearchParams(wizardSearchParamsHarness.state.query),
}));

import { useNewRunWizardSteps } from "./use-new-run-wizard-steps";

function WizardSearchParamsRerenderHost({ children }: { readonly children: ReactNode }) {
  useSyncExternalStore(
    wizardSearchParamsHarness.subscribe,
    () => wizardSearchParamsHarness.state.query,
    () => "",
  );

  return createElement("div", null, children);
}

const baseOptions = {
  baselineFirst: false,
  embeddedInPathSwitcher: true,
  wizardMode: "full" as const,
  runId: null,
  showQuickTrack: false,
  commitPresentationContext: {
    hasCommittedManifest: false,
    latestCommittedRunId: null,
    latestRunId: null,
  },
  advancedConfigurationOptIn: true,
  watchedWizardValues: undefined,
  hasPendingEvidence: false,
  trigger: vi.fn().mockResolvedValue(true),
  persistBaselineMetricsIfNeeded: vi.fn().mockResolvedValue(true),
  setStepValidationMessage: vi.fn(),
};

describe("useNewRunWizardSteps", () => {
  beforeEach(() => {
    wizardSearchParamsHarness.reset();
  });

  it("follows step= URL changes without a popstate event", () => {
    const { result, rerender } = renderHook(() => useNewRunWizardSteps(baseOptions), {
      wrapper: WizardSearchParamsRerenderHost,
    });

    expect(result.current.stepIndex).toBe(0);

    wizardSearchParamsHarness.applyHref("/architecture/reviews/new?step=3");
    rerender();

    expect(result.current.stepIndex).toBe(3);
  });

  it("resets to step 0 when step= is cleared without a popstate event", () => {
    wizardSearchParamsHarness.state.query = "step=3";
    const { result, rerender } = renderHook(() => useNewRunWizardSteps(baseOptions), {
      wrapper: WizardSearchParamsRerenderHost,
    });

    expect(result.current.stepIndex).toBe(3);

    wizardSearchParamsHarness.applyHref("/architecture/reviews/new");
    rerender();

    expect(result.current.stepIndex).toBe(0);
  });

  it("shows quick track chrome when quick mode already has a run id even on a non-track step deep link", () => {
    wizardSearchParamsHarness.state.query = "step=0";

    const { result } = renderHook(
      () =>
        useNewRunWizardSteps({
          ...baseOptions,
          wizardMode: "quick",
          runId: "run-quick",
          showQuickTrack: true,
        }),
      { wrapper: WizardSearchParamsRerenderHost },
    );

    expect(result.current.stepIndex).toBe(0);
    expect(result.current.showQuickStartWizard).toBe(false);
    expect(result.current.showSimplifiedPilotWizard).toBe(false);
  });

  it("writes wizard step from useSearchParams when window.location.search lags after soft navigation", () => {
    wizardSearchParamsHarness.applySearchParamsQuery("");
    wizardSearchParamsHarness.setWindowLocationSearch("staleToolbar=old");

    const { result } = renderHook(() => useNewRunWizardSteps(baseOptions), {
      wrapper: WizardSearchParamsRerenderHost,
    });

    result.current.goToStep(2);

    expect(wizardSearchParamsHarness.state.query).toContain("step=2");
    expect(wizardSearchParamsHarness.state.query).not.toContain("staleToolbar");
  });

  it("keeps wizard step from useSearchParams when popstate reads lagging window.location.search", () => {
    wizardSearchParamsHarness.applySearchParamsQuery("");
    wizardSearchParamsHarness.setWindowLocationSearch("step=3");

    const { result } = renderHook(() => useNewRunWizardSteps(baseOptions), {
      wrapper: WizardSearchParamsRerenderHost,
    });

    expect(result.current.stepIndex).toBe(0);

    fireEvent(window, new PopStateEvent("popstate"));

    expect(result.current.stepIndex).toBe(0);
  });

  it("canonicalizes an out-of-range deep-linked step in the URL", async () => {
    wizardSearchParamsHarness.state.query = "step=999";
    const { result } = renderHook(() => useNewRunWizardSteps(baseOptions), {
      wrapper: WizardSearchParamsRerenderHost,
    });

    await waitFor(() => {
      expect(result.current.stepIndex).toBe(result.current.stepDefinitions.length - 1);
    });

    expect(wizardSearchParamsHarness.state.query).toBe(
      `step=${result.current.stepDefinitions.length - 1}`,
    );
  });
});
