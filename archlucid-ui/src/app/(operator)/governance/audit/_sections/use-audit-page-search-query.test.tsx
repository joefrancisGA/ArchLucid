import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { act, renderHook } from "@testing-library/react";
import type { ReactNode } from "react";
import { describe, expect, it, vi } from "vitest";

import type { AuditEvent, CursorPagedResponse } from "@/lib/api";

import { fetchAuditEventsSearch } from "./audit-events-query-fetch";
import type { AuditFilterFields } from "./audit-page-helpers";
import { useAuditPageSearchQuery } from "./use-audit-page-search-query";

vi.mock("@/components/WorkspaceActiveRunContext", () => ({ useWorkspaceActiveRun: () => null }));
vi.mock("@/hooks/use-operator-scope-query-key", () => ({
  useOperatorScopeQueryKey: () => ({ tenantId: "tenant", workspaceId: "workspace", projectId: "project" }),
}));
vi.mock("./audit-events-query-fetch", async (importOriginal) => ({
  ...await importOriginal<typeof import("./audit-events-query-fetch")>(),
  fetchAuditEventsSearch: vi.fn(),
}));

function filters(eventType: string): AuditFilterFields {
  return { eventType, fromUtc: "", toUtc: "", correlationId: "", actorUserId: "", runId: "" };
}

function page(eventId: string, nextCursor: string | null = null): CursorPagedResponse<AuditEvent> {
  return {
    items: [{
      eventId, occurredUtc: "2026-01-01T00:00:00Z", eventType: "review",
      actorUserId: "user", actorUserName: "Reviewer", tenantId: "tenant",
      workspaceId: "workspace", projectId: "project", runId: null,
      manifestId: null, artifactId: null, dataJson: "{}", correlationId: null,
    }],
    nextCursor,
    hasMore: nextCursor !== null,
    requestedTake: 200,
  };
}

function mountSearch(currentFilters: () => AuditFilterFields) {
  const client = new QueryClient({ defaultOptions: { queries: { retry: false } } });
  const searchParams = new URLSearchParams("runId=defer-auto-search") as
    Parameters<typeof useAuditPageSearchQuery>[0]["searchParams"];
  const router = {
    replace: vi.fn(),
  } as unknown as Parameters<typeof useAuditPageSearchQuery>[0]["router"];
  return renderHook(() => useAuditPageSearchQuery({
    currentFilters, runId: "", setFailure: vi.fn(), pathname: "/governance/audit", searchParams, router,
  }), {
    wrapper: ({ children }: { children: ReactNode }) =>
      <QueryClientProvider client={client}>{children}</QueryClientProvider>,
  });
}

describe("audit search paging", () => {
  it("does not let an older first-page search replace newer results", async () => {
    const draft = filters("old-filter");
    const older = Promise.withResolvers<CursorPagedResponse<AuditEvent>>();
    const fetch = vi.mocked(fetchAuditEventsSearch);
    fetch.mockReturnValueOnce(older.promise).mockResolvedValueOnce(page("newer", "newer-cursor"));
    const { result } = mountSearch(() => draft);
    let pending!: Promise<void>;
    act(() => { pending = result.current.runSearch(); });

    await act(() => result.current.runSearchForFilters(filters("saved-view")));
    await act(async () => {
      older.resolve(page("older"));
      await pending;
    });

    expect(result.current.events.map((event) => event.eventId)).toEqual(["newer"]);
    expect(result.current.hasMoreResults).toBe(true);
  });

  it("lets a new search invalidate paging before its first page settles", async () => {
    const older = Promise.withResolvers<CursorPagedResponse<AuditEvent>>();
    const replacement = Promise.withResolvers<CursorPagedResponse<AuditEvent>>();
    const fetch = vi.mocked(fetchAuditEventsSearch);
    fetch.mockResolvedValueOnce(page("first", "cursor-two"))
      .mockReturnValueOnce(older.promise)
      .mockReturnValueOnce(replacement.promise);
    const { result } = mountSearch(() => filters("old"));
    await act(() => result.current.runSearch());

    let paging!: Promise<void>;
    act(() => { paging = result.current.loadMore(); });
    let searching!: Promise<void>;
    act(() => { searching = result.current.runSearchForFilters(filters("new")); });
    await act(async () => {
      older.resolve(page("stale-next-page"));
      await paging;
    });

    expect(result.current.events.map((event) => event.eventId)).toEqual(["first"]);
    expect(result.current.searching).toBe(true);

    await act(async () => {
      replacement.resolve(page("replacement"));
      await searching;
    });
    expect(result.current.events.map((event) => event.eventId)).toEqual(["replacement"]);
  });

  it("can continue from an empty page that has a live cursor", async () => {
    const fetch = vi.mocked(fetchAuditEventsSearch);
    fetch.mockResolvedValueOnce({ items: [], hasMore: true, nextCursor: "cursor-two", requestedTake: 200 })
      .mockResolvedValueOnce(page("after-empty"));
    const { result } = mountSearch(() => filters("review"));
    await act(() => result.current.runSearch());
    await act(() => result.current.loadMore());

    expect(result.current.events.map((event) => event.eventId)).toEqual(["after-empty"]);
  });

  it("continues the applied search even after the filter form is edited", async () => {
    let draft = filters("review");
    const fetch = vi.mocked(fetchAuditEventsSearch);
    fetch.mockResolvedValueOnce(page("first", "cursor-two")).mockResolvedValueOnce(page("second"));
    const { result } = mountSearch(() => draft);

    await act(() => result.current.runSearch());
    draft = filters("unapplied");
    await act(() => result.current.loadMore());

    expect(fetch).toHaveBeenLastCalledWith(filters("review"), "cursor-two");
    expect(result.current.events.map((event) => event.eventId)).toEqual(["first", "second"]);
  });

  it("ignores an old cursor response after a replacement search succeeds", async () => {
    let draft = filters("review");
    const older = Promise.withResolvers<CursorPagedResponse<AuditEvent>>();
    const fetch = vi.mocked(fetchAuditEventsSearch);
    fetch.mockResolvedValueOnce(page("first", "cursor-two"))
      .mockReturnValueOnce(older.promise)
      .mockResolvedValueOnce(page("replacement"));
    const { result } = mountSearch(() => draft);
    await act(() => result.current.runSearch());

    let pending!: Promise<void>;
    act(() => { pending = result.current.loadMore(); });
    draft = filters("replacement-filter");
    await act(() => result.current.runSearch());
    await act(async () => {
      older.resolve(page("outdated", "outdated-cursor"));
      await pending;
    });

    expect(result.current.events.map((event) => event.eventId)).toEqual(["replacement"]);
    expect(result.current.hasMoreResults).toBe(false);
  });
});
