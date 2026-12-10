import { act } from "@testing-library/react";
import { createElement, useSyncExternalStore, type ReactElement, type ReactNode } from "react";

export type SearchParamsUrlSyncState = {
  query: string;
  /** When set, `readWindowLocationSearch` returns this instead of `query`. */
  windowQuery: string | null;
};

export type SearchParamsUrlSyncHarness = {
  readonly state: SearchParamsUrlSyncState;
  /** Server snapshot captured at creation. Reset does not change it. */
  readonly serverQuery: string;
  subscribe(listener: () => void): () => void;
  applyQuery(query: string): void;
  setWindowLocationSearch(query: string): void;
  readWindowLocationSearch(): string;
  reset(): void;
};

declare global {
  var __archlucidCreateSearchParamsUrlSyncHarness: (
    initialQuery: string,
  ) => SearchParamsUrlSyncHarness;
}

function requireQuery(query: string, label: string): void {
  if (query == null) {
    throw new Error(`${label} is required.`);
  }
}

/**
 * Notifies `useSyncExternalStore` subscribers inside `act`.
 * `act` flushes the render before the caller continues. Nested `act` is valid
 * when a spec already wraps the query update.
 */
export function notifyExternalStoreListeners(listeners: ReadonlySet<() => void>): void {
  if (listeners == null) {
    throw new Error("External store listeners are required.");
  }

  act(() => {
    for (const listener of listeners) {
      listener();
    }
  });
}

/** Query-string store for URL-sync specs. `applyQuery` rerenders subscribed hosts. */
export function createSearchParamsUrlSyncHarness(initialQuery: string): SearchParamsUrlSyncHarness {
  requireQuery(initialQuery, "Initial search params query");

  const listeners = new Set<() => void>();
  const state: SearchParamsUrlSyncState = {
    query: initialQuery,
    windowQuery: null,
  };

  return {
    state,
    serverQuery: initialQuery,
    subscribe(listener: () => void): () => void {
      if (listener == null) {
        throw new Error("Search params listener is required.");
      }

      listeners.add(listener);

      return () => {
        listeners.delete(listener);
      };
    },
    applyQuery(query: string): void {
      requireQuery(query, "Search params query");
      state.query = query;
      notifyExternalStoreListeners(listeners);
    },
    setWindowLocationSearch(query: string): void {
      requireQuery(query, "Window location search");
      // Navigation mocks read this field directly. It is not the store snapshot.
      state.windowQuery = query;
    },
    readWindowLocationSearch(): string {
      if (state.windowQuery == null) {
        return state.query;
      }

      return state.windowQuery;
    },
    reset(): void {
      // beforeEach calls reset after unmount. Notifying here would update a detached tree.
      state.query = initialQuery;
      state.windowQuery = null;
    },
  };
}

/** Rerenders children when the harness query changes, including soft-nav updates with no popstate. */
export function SearchParamsUrlSyncRerenderHost(props: {
  readonly harness: SearchParamsUrlSyncHarness;
  readonly children: ReactNode;
}): ReactElement {
  const harness = props.harness;

  useSyncExternalStore(
    harness.subscribe,
    () => harness.state.query,
    () => harness.serverQuery,
  );

  return createElement("div", null, props.children);
}
