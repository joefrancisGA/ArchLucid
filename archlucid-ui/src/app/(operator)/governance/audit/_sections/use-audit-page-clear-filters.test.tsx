import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { act, renderHook, waitFor } from "@testing-library/react";
import type { ReactNode } from "react";
import { afterEach, describe, expect, it, vi } from "vitest";

import { fetchAuditEventsSearch } from "./audit-events-query-fetch";
import { useAuditPageSearch } from "./use-audit-page-search";

const pathname = "/governance/audit";
const router = { replace: vi.fn() };
let searchParams: URLSearchParams;

vi.mock("next/navigation", () => ({
  usePathname: () => pathname,
  useRouter: () => router,
  useSearchParams: () => searchParams,
}));
vi.mock("@/components/WorkspaceActiveRunContext", () => ({ useWorkspaceActiveRun: () => null }));
vi.mock("@/hooks/use-operator-scope-query-key", () => ({
  useOperatorScopeQueryKey: () => ({ tenantId: "tenant", workspaceId: "workspace", projectId: "project" }),
}));
vi.mock("./audit-events-query-fetch", async (importOriginal) => ({
  ...await importOriginal<typeof import("./audit-events-query-fetch")>(),
  fetchAuditEventsSearch: vi.fn(),
}));

describe("Audit Clear filters", () => {
  afterEach(() => {
    window.history.replaceState(null, "", "/");
    vi.clearAllMocks();
  });

  it("clears the complete search URL and does not restore a stale cursor or filters when results arrive", async () => {
    const query = new URLSearchParams({
      runId: "run-7",
      action: "ReviewCommitted",
      actor: "operator",
      q: "correlation",
      range: "7d",
      from: "2026-11-02T08:00",
      to: "2026-11-05T12:00",
      cursor: "old-page",
      view: "table",
      advanced: "1",
    });
    searchParams = query;
    window.history.replaceState(null, "", `${pathname}?${query.toString()}`);
    const fetch = vi.mocked(fetchAuditEventsSearch).mockResolvedValue({
      items: [], hasMore: false, nextCursor: null, requestedTake: 200,
    });
    const client = new QueryClient({ defaultOptions: { queries: { retry: false } } });
    const { result } = renderHook(() => useAuditPageSearch({ eventTypes: [], typesLoadFailure: null }, true), {
      wrapper: ({ children }: { children: ReactNode }) => (
        <QueryClientProvider client={client}>{children}</QueryClientProvider>
      ),
    });

    await waitFor(() => {
      expect(fetch).toHaveBeenCalled();
      expect(result.current.searching).toBe(false);
    });
    router.replace.mockClear();
    fetch.mockClear();

    // App Router has not acknowledged replace yet, so callbacks still see the old search snapshot.
    await act(() => result.current.clearFiltersAndSearch());

    expect(router.replace.mock.calls).toEqual([
      [`${pathname}?view=table&advanced=1`, { scroll: false }],
    ]);
    expect(fetch).toHaveBeenCalledWith({
      eventType: "", fromUtc: "", toUtc: "", correlationId: "", actorUserId: "", runId: "",
    }, undefined);
  });
});
