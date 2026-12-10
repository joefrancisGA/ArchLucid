import { render, screen } from "@testing-library/react";
import { readdirSync, readFileSync, statSync } from "node:fs";
import path from "node:path";
import { fileURLToPath } from "node:url";
import { createElement, useSyncExternalStore } from "react";
import { describe, expect, it, vi } from "vitest";

import {
  createSearchParamsUrlSyncHarness,
  notifyExternalStoreListeners,
  SearchParamsUrlSyncRerenderHost,
  type SearchParamsUrlSyncHarness,
} from "@/testing/search-params-url-sync-harness";

const hoistedHarness = vi.hoisted(() =>
  globalThis.__archlucidCreateSearchParamsUrlSyncHarness("tab=one"),
);

vi.mock("next/navigation", () => ({
  useSearchParams: () => new URLSearchParams(hoistedHarness.state.query),
}));

function QueryProbe(props: { readonly harness: SearchParamsUrlSyncHarness }) {
  const query = useSyncExternalStore(
    props.harness.subscribe,
    () => props.harness.state.query,
    () => props.harness.serverQuery,
  );

  return createElement("output", { "data-testid": "query" }, query);
}

function renderHost(harness: SearchParamsUrlSyncHarness) {
  return render(
    createElement(SearchParamsUrlSyncRerenderHost, { harness }, createElement(QueryProbe, { harness })),
  );
}

describe("search params url sync harness", () => {
  it("requires a query string", () => {
    expect(() => createSearchParamsUrlSyncHarness(null as unknown as string)).toThrow(
      "Initial search params query is required.",
    );

    const harness = createSearchParamsUrlSyncHarness("");

    expect(() => harness.applyQuery(null as unknown as string)).toThrow("Search params query is required.");
    expect(() => harness.setWindowLocationSearch(null as unknown as string)).toThrow(
      "Window location search is required.",
    );
    expect(() => harness.subscribe(null as unknown as () => void)).toThrow(
      "Search params listener is required.",
    );
    expect(() => notifyExternalStoreListeners(null as unknown as ReadonlySet<() => void>)).toThrow(
      "External store listeners are required.",
    );
  });

  it("updates the query and rerenders the host inside act", () => {
    const harness = createSearchParamsUrlSyncHarness("tab=one");
    const errors: string[] = [];
    const spy = vi.spyOn(console, "error").mockImplementation((message?: unknown) => {
      errors.push(String(message));
    });

    renderHost(harness);
    expect(screen.getByTestId("query")).toHaveTextContent("tab=one");

    harness.applyQuery("tab=two");

    expect(harness.state.query).toBe("tab=two");
    expect(screen.getByTestId("query")).toHaveTextContent("tab=two");
    expect(errors.some((message) => message.includes("not wrapped in act"))).toBe(false);
    spy.mockRestore();
  });

  it("keeps window location search off the store snapshot until reset", () => {
    const harness = createSearchParamsUrlSyncHarness("tab=one");
    const seen: string[] = [];
    const unsubscribe = harness.subscribe(() => {
      seen.push(harness.state.query);
    });

    harness.setWindowLocationSearch("stale=1");

    expect(harness.readWindowLocationSearch()).toBe("stale=1");
    expect(seen).toEqual([]);

    harness.applyQuery("tab=two");

    expect(harness.readWindowLocationSearch()).toBe("stale=1");
    expect(seen).toEqual(["tab=two"]);

    harness.reset();

    expect(harness.state.query).toBe("tab=one");
    expect(harness.readWindowLocationSearch()).toBe("tab=one");
    expect(harness.serverQuery).toBe("tab=one");
    expect(seen).toEqual(["tab=two"]);
    unsubscribe();
  });

  it("can be created inside vi.hoisted for a next/navigation mock", () => {
    hoistedHarness.reset();
    renderHost(hoistedHarness);

    hoistedHarness.applyQuery("reviewTab=overview");

    expect(screen.getByTestId("query")).toHaveTextContent("reviewTab=overview");
    hoistedHarness.reset();
  });

  it("applies a query before any host has subscribed", () => {
    const harness = createSearchParamsUrlSyncHarness("tab=one");

    expect(() => harness.applyQuery("tab=two")).not.toThrow();
    expect(harness.state.query).toBe("tab=two");
  });

  it("stops notifying a listener after unsubscribe", () => {
    const harness = createSearchParamsUrlSyncHarness("tab=one");
    const seen: string[] = [];
    const unsubscribe = harness.subscribe(() => {
      seen.push(harness.state.query);
    });

    harness.applyQuery("tab=two");
    unsubscribe();
    harness.applyQuery("tab=three");

    expect(seen).toEqual(["tab=two"]);
    expect(harness.state.query).toBe("tab=three");
  });

  it("keeps url-sync specs on the shared listener notification", () => {
    const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), "..");
    const offenders: string[] = [];
    const forbidden = ["for", "(const listener of listeners)"].join(" ");

    collectTestSources(root, offenders, forbidden);

    expect(offenders).toEqual([]);
  });
});

function collectTestSources(directory: string, offenders: string[], forbidden: string): void {
  for (const entry of readdirSync(directory)) {
    const fullPath = path.join(directory, entry);
    const isDirectory = statSync(fullPath).isDirectory();

    if (isDirectory) {
      if (entry === "node_modules") {
        continue;
      }

      collectTestSources(fullPath, offenders, forbidden);
      continue;
    }

    if (!isUrlSyncSource(entry)) {
      continue;
    }

    if (entry === "search-params-url-sync-harness.test.tsx") {
      continue;
    }

    const source = readFileSync(fullPath, "utf8");

    if (!source.includes("useSyncExternalStore") && !source.includes("notifyExternalStoreListeners")) {
      continue;
    }

    if (source.includes(forbidden)) {
      offenders.push(path.relative(path.resolve(path.dirname(fileURLToPath(import.meta.url)), "..", ".."), fullPath));
    }
  }
}

function isUrlSyncSource(entry: string): boolean {
  if (entry.endsWith(".test.ts") || entry.endsWith(".test.tsx")) {
    return true;
  }

  return entry === "new-run-wizard-test-helpers.ts";
}
