import { renderHook, act, waitFor, fireEvent, type ReactNode } from "@testing-library/react";
import { createElement, useSyncExternalStore } from "react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { REVIEW_INTAKE_EXAMPLE_TEMPLATES } from "@/lib/operator/operator-home-example-request";

import { GUIDED_INTAKE_SCOPE_CONFIRMATION_BLOCKER } from "@/lib/guided-intake-copy";

import { resetGuidedIntakeExampleTemplatePrefillAppliedIdsForTests } from "./guided-intake-example-template-prefill-once";
import { useGuidedIntakeBriefForm } from "./use-guided-intake-brief-form";
import { notifyExternalStoreListeners } from "@/testing/search-params-url-sync-harness";

const scopeGateSearchParamsHarness = vi.hoisted(() => {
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
    readWindowLocationSearch: () => scopeGateSearchParamsHarness.readWindowLocationSearch(),
    commitHrefIfChanged: (href: string, _options?: { readonly notify?: boolean }) => {
      scopeGateSearchParamsHarness.applyHref(href);

      return true;
    },
  };
});

const replaceMock = vi.fn();

vi.mock("next/navigation", () => ({
  useRouter: () => ({ replace: replaceMock }),
  usePathname: () => "/architecture/reviews/new",
  useSearchParams: () => new URLSearchParams(scopeGateSearchParamsHarness.state.query),
}));

function ScopeGateSearchParamsRerenderHost({ children }: { readonly children: ReactNode }) {
  useSyncExternalStore(
    scopeGateSearchParamsHarness.subscribe,
    () => scopeGateSearchParamsHarness.state.query,
    () => "",
  );

  return createElement("div", null, children);
}

describe("useGuidedIntakeBriefForm", () => {
  const exampleTemplate =
    REVIEW_INTAKE_EXAMPLE_TEMPLATES.find((row) => row.id === "customer-intake-modernization") ??
    REVIEW_INTAKE_EXAMPLE_TEMPLATES[0]!;

  beforeEach(() => {
    replaceMock.mockReset();
    scopeGateSearchParamsHarness.reset();
    resetGuidedIntakeExampleTemplatePrefillAppliedIdsForTests();
  });

  it("clears stale scopeGate from the address bar when closing the gate after URL ref syncs before React state", () => {
    scopeGateSearchParamsHarness.applyHref("/architecture/reviews/new?scopeGate=1");

    const { result, rerender } = renderHook(
      () => useGuidedIntakeBriefForm({ exampleTemplate: null, isCreateArchitectureFlow: false }),
      { wrapper: ScopeGateSearchParamsRerenderHost },
    );

    expect(result.current.scopeGateOpen).toBe(true);

    act(() => {
      scopeGateSearchParamsHarness.applySearchParamsQuery("");
      scopeGateSearchParamsHarness.setWindowLocationSearch("scopeGate=1");
      result.current.setScopeGateOpen(false);
    });

    expect(scopeGateSearchParamsHarness.state.query).not.toContain("scopeGate=");
    expect(result.current.scopeGateOpen).toBe(false);
  });

  it("keeps scope gate closed from useSearchParams when popstate reads lagging window.location.search", () => {
    scopeGateSearchParamsHarness.applySearchParamsQuery("");
    scopeGateSearchParamsHarness.setWindowLocationSearch("scopeGate=1");

    const { result } = renderHook(
      () => useGuidedIntakeBriefForm({ exampleTemplate: null, isCreateArchitectureFlow: false }),
      { wrapper: ScopeGateSearchParamsRerenderHost },
    );

    expect(result.current.scopeGateOpen).toBe(false);

    fireEvent(window, new PopStateEvent("popstate"));

    expect(result.current.scopeGateOpen).toBe(false);
  });

  it("follows scopeGate= URL changes without a popstate event", () => {
    scopeGateSearchParamsHarness.state.query = "scopeGate=1";

    const { result, rerender } = renderHook(
      () =>
        useGuidedIntakeBriefForm({
          exampleTemplate: null,
          isCreateArchitectureFlow: false,
        }),
      { wrapper: ScopeGateSearchParamsRerenderHost },
    );

    expect(result.current.scopeGateOpen).toBe(true);

    scopeGateSearchParamsHarness.applyHref("/architecture/reviews/new");
    rerender();

    expect(result.current.scopeGateOpen).toBe(false);
  });

  it("blocks advance when scopeGate URL is set but scope bullets are not confirmed", () => {
    scopeGateSearchParamsHarness.state.query = "scopeGate=1";

    const { result } = renderHook(() =>
      useGuidedIntakeBriefForm({
        exampleTemplate: null,
        isCreateArchitectureFlow: false,
      }),
    );

    expect(result.current.scopeGateOpen).toBe(true);
    expect(result.current.scopeBullets).toEqual([]);
    expect(result.current.advanceBlockers).toContain(GUIDED_INTAKE_SCOPE_CONFIRMATION_BLOCKER);
  });

  it("clears scope confirmation blocker when scope bullets are confirmed after scopeGate URL prefill", () => {
    scopeGateSearchParamsHarness.state.query = "scopeGate=1";

    const { result } = renderHook(() =>
      useGuidedIntakeBriefForm({
        exampleTemplate: null,
        isCreateArchitectureFlow: false,
      }),
    );

    act(() => {
      result.current.setScopeBullets([
        {
          id: "scope-1",
          kind: "system",
          label: "Primary System or Architecture",
          value: "Retail API",
          source: "inferred",
        },
      ]);
    });

    expect(result.current.scopeGateOpen).toBe(true);
    expect(result.current.advanceBlockers).not.toContain(GUIDED_INTAKE_SCOPE_CONFIRMATION_BLOCKER);
  });

  it("still prefills a different example template id in the same browser session", async () => {
    const firstTemplate =
      REVIEW_INTAKE_EXAMPLE_TEMPLATES.find((row) => row.id === "customer-intake-modernization") ??
      REVIEW_INTAKE_EXAMPLE_TEMPLATES[0]!;
    const secondTemplate =
      REVIEW_INTAKE_EXAMPLE_TEMPLATES.find((row) => row.id === "saas-readiness") ??
      REVIEW_INTAKE_EXAMPLE_TEMPLATES[1]!;

    const first = renderHook(() =>
      useGuidedIntakeBriefForm({
        exampleTemplate: firstTemplate,
        isCreateArchitectureFlow: false,
      }),
    );

    await waitFor(() => {
      expect(first.result.current.freeTextIntent).toBe(firstTemplate.briefText);
    });

    first.unmount();

    const second = renderHook(() =>
      useGuidedIntakeBriefForm({
        exampleTemplate: secondTemplate,
        isCreateArchitectureFlow: false,
      }),
    );

    await waitFor(() => {
      expect(second.result.current.freeTextIntent).toBe(secondTemplate.briefText);
    });
  });

  it("applies example template prefill only once across hook remounts", async () => {
    const first = renderHook(() =>
      useGuidedIntakeBriefForm({
        exampleTemplate,
        isCreateArchitectureFlow: false,
      }),
    );

    await waitFor(() => {
      expect(first.result.current.freeTextIntent).toBe(exampleTemplate.briefText);
    });

    act(() => {
      first.result.current.setFreeTextIntent("Operator-edited intent");
      first.result.current.setBusinessOutcome("Operator-edited outcome");
      first.result.current.setSystemName("Operator-edited system");
    });

    first.unmount();

    const second = renderHook(() =>
      useGuidedIntakeBriefForm({
        exampleTemplate,
        isCreateArchitectureFlow: false,
      }),
    );

    await waitFor(() => {
      expect(second.result.current.freeTextIntent).toBe("");
    });

    expect(second.result.current.businessOutcome).toBe("");
    expect(second.result.current.systemName).toBe("");
  });

  it("rewrites guided intake brief when preset changes without remounting", async () => {
    scopeGateSearchParamsHarness.applySearchParamsQuery(
      "path=guided-intake&preset=starter-api-platform-b2b",
    );

    const { result, rerender } = renderHook(
      () =>
        useGuidedIntakeBriefForm({
          exampleTemplate: null,
          isCreateArchitectureFlow: false,
          requiresSystemName: true,
        }),
      { wrapper: ScopeGateSearchParamsRerenderHost },
    );

    await waitFor(() => {
      expect(result.current.systemName).toBe("PartnerApiPlatform");
    });

    act(() => {
      scopeGateSearchParamsHarness.applySearchParamsQuery(
        "path=guided-intake&preset=starter-internal-operations-portal",
      );
    });
    rerender();

    await waitFor(() => {
      expect(result.current.systemName).toBe("InternalOpsPortal");
    });

    expect(result.current.freeTextIntent).toContain("Internal-only operations");
  });

  it("prefills guided intake from a starter preset", async () => {
    scopeGateSearchParamsHarness.state.query = "path=guided-intake&preset=starter-api-platform-b2b";

    const { result } = renderHook(() =>
      useGuidedIntakeBriefForm({
        exampleTemplate: null,
        isCreateArchitectureFlow: false,
        requiresSystemName: true,
      }),
    );

    await waitFor(() => {
      expect(result.current.systemName).toBe("PartnerApiPlatform");
    });

    expect(result.current.freeTextIntent).toContain("B2B API platform");
    expect(result.current.businessOutcome).toContain("API platform (B2B)");
  });

  it("keeps the example template brief when a starter preset is also on the guided intake URL", async () => {
    // Quick start lets ?template= override ?preset=. Guided intake reads both on one mount.
    scopeGateSearchParamsHarness.state.query =
      "path=guided-intake&template=customer-intake-modernization&preset=starter-api-platform-b2b";

    const { result } = renderHook(() =>
      useGuidedIntakeBriefForm({
        exampleTemplate,
        isCreateArchitectureFlow: false,
        requiresSystemName: true,
      }),
    );

    await waitFor(() => {
      expect(result.current.systemName).toBe(exampleTemplate.systemName);
    });

    expect(result.current.freeTextIntent).toBe(exampleTemplate.briefText);
    expect(result.current.businessOutcome).toBe(exampleTemplate.businessOutcome);
  });

  it("applies the starter preset after the example template leaves the guided intake URL", async () => {
    scopeGateSearchParamsHarness.state.query =
      "path=guided-intake&template=customer-intake-modernization&preset=starter-api-platform-b2b";

    const { result, rerender } = renderHook(
      ({ example }: { example: typeof exampleTemplate | null }) =>
        useGuidedIntakeBriefForm({
          exampleTemplate: example,
          isCreateArchitectureFlow: false,
          requiresSystemName: true,
        }),
      { initialProps: { example: exampleTemplate } },
    );

    await waitFor(() => {
      expect(result.current.systemName).toBe(exampleTemplate.systemName);
    });

    scopeGateSearchParamsHarness.state.query = "path=guided-intake&preset=starter-api-platform-b2b";
    rerender({ example: null });

    await waitFor(() => {
      expect(result.current.systemName).toBe("PartnerApiPlatform");
    });

    expect(result.current.freeTextIntent).toContain("B2B API platform");
  });

  it("keeps architecture brief present when attachments exist with partial typed brief (P-09)", () => {
    const file = new File(["diagram"], "topology.png", { type: "image/png" });

    const { result } = renderHook(() =>
      useGuidedIntakeBriefForm({
        exampleTemplate: null,
        isCreateArchitectureFlow: false,
        requiresSystemName: true,
      }),
    );

    act(() => {
      result.current.setFreeTextIntent("Short");
      result.current.setEvidenceFiles([file]);
    });

    expect(result.current.guidedIntakeEvidencePresence.hasArchitectureBrief).toBe(true);
  });
});
