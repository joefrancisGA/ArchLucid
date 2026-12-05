import { act, renderHook, waitFor } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import { useSignedRecordsListFetch } from "./use-signed-records-list-fetch";

const mocks = vi.hoisted(() => ({ replace: vi.fn(), listRuns: vi.fn(), demoRuns: vi.fn() }));
const router = { replace: mocks.replace };
let searchParams = new URLSearchParams();

vi.mock("next/navigation", async (importOriginal) => ({
  ...await importOriginal<typeof import("next/navigation")>(),
  useRouter: () => router,
  useSearchParams: () => searchParams,
}));
vi.mock("@/lib/api", () => ({ listRunsByProjectPaged: mocks.listRuns }));
vi.mock("@/lib/operator/operator-static-demo", () => ({
  tryStaticDemoRunSummariesPaged: mocks.demoRuns,
}));

const listPath = "/governance/sealed-records";
const options = {
  enrichRows: vi.fn(async () => {}),
  resetRetryState: vi.fn(),
  onPaginationPageChange: vi.fn(),
};

function setLocation(query = "") {
  searchParams = new URLSearchParams(query);
  window.history.replaceState(null, "", query ? `${listPath}?${query}` : listPath);
}

describe("sealed-record pagination", () => {
  beforeEach(() => {
    mocks.listRuns.mockReset();
    mocks.demoRuns.mockReset().mockReturnValue(null);
    mocks.listRuns.mockResolvedValue({ items: [], requestedTake: 100, hasMore: true, nextCursor: "page-2" });
  });

  it.each([
    { query: "cursor=later", hasMore: false, nextCursor: null },
    { query: "", hasMore: true, nextCursor: "later" },
  ])("does not insert a sample into a live cursor stream", async ({ query, hasMore, nextCursor }) => {
    mocks.demoRuns.mockReturnValue({
      items: [{ runId: "sample-review", hasGoldenManifest: true, goldenManifestId: "sample-record" }],
    });
    mocks.listRuns.mockResolvedValue({ items: [], requestedTake: 100, hasMore, nextCursor });
    setLocation(query);

    const { result } = renderHook(() => useSignedRecordsListFetch(options));

    await waitFor(() => expect(result.current.loading).toBe(false));
    expect(result.current).toMatchObject({ rows: [], usedStaticFallback: false, hasMore, nextCursor });
  });

  it("uses the original cursor across a concurrent insert and discards the old page after a filter reset", async () => {
    const row = (runId: string) => ({ runId, hasGoldenManifest: true, goldenManifestId: `seal-${runId}` });
    const page = (items: ReturnType<typeof row>[], nextCursor?: string) =>
      ({ items, requestedTake: 100, hasMore: nextCursor !== undefined, nextCursor });
    let completeOldPage!: (value: unknown) => void;
    mocks.listRuns
      .mockResolvedValueOnce(page([row("record-2"), row("record-1")], "before-record-1"))
      .mockResolvedValueOnce(page([row("record-0")]))
      .mockReturnValueOnce(new Promise((resolve) => { completeOldPage = resolve; }))
      .mockResolvedValueOnce(page([row("record-3"), row("record-2")], "before-record-2"));
    setLocation();
    const { result, rerender } = renderHook(() => useSignedRecordsListFetch(options));
    await waitFor(() => expect(result.current.rows.map((record) => record.runId)).toEqual(["record-2", "record-1"]));

    act(() => result.current.goToNextPage());
    await waitFor(() => expect(result.current.rows.map((record) => record.runId)).toEqual(["record-0"]));
    expect(mocks.listRuns).toHaveBeenNthCalledWith(2, expect.any(String), 2, 100,
      expect.objectContaining({ cursor: "before-record-1" }));
    setLocation("cursor=before-record-1");
    rerender();
    act(() => { void result.current.loadRows({ page: 2, cursor: "before-record-1" }); });
    setLocation("q=current");
    rerender();
    await waitFor(() => expect(result.current.rows.map((record) => record.runId)).toEqual(["record-3", "record-2"]));
    await act(async () => completeOldPage(page([row("record-0")])));

    await waitFor(() => expect(result.current.rows.map((record) => record.runId)).toEqual(["record-3", "record-2"]));
    await waitFor(() => expect(result.current).toMatchObject({ page: 1, cursor: "" }));
  });

  afterEach(() => window.history.replaceState(null, "", "/"));

  it("applies the current request after Strict Mode replays its effects", async () => {
    setLocation();
    const { result } = renderHook(() => useSignedRecordsListFetch(options), { reactStrictMode: true });

    await waitFor(() => expect(result.current.loading).toBe(false));
    expect(result.current).toMatchObject({ hasMore: true, nextCursor: "page-2" });
  });

  it("returns to page one from a bookmark containing a cursor", async () => {
    setLocation("cursor=page-2");
    const { result, rerender } = renderHook(() => useSignedRecordsListFetch(options));
    await waitFor(() => expect(result.current.loading).toBe(false));

    act(() => result.current.goToPreviousPage());

    expect(mocks.replace).toHaveBeenCalledExactlyOnceWith(listPath, { scroll: false });
    expect(result.current).toMatchObject({ page: 1, cursor: "", cursorHistoryLength: 0 });
    setLocation();
    rerender();
    await waitFor(() => expect(mocks.listRuns).toHaveBeenLastCalledWith(
      expect.any(String), 1, 100, expect.objectContaining({ cursor: "" }),
    ));
  });

  it("keeps the next page selected while the URL update is pending", async () => {
    setLocation();
    const { result, rerender } = renderHook(() => useSignedRecordsListFetch(options));
    await waitFor(() => expect(result.current.loading).toBe(false));

    act(() => result.current.goToNextPage());

    expect(result.current).toMatchObject({ page: 2, cursor: "page-2", cursorHistoryLength: 1 });
    setLocation("cursor=page-2");
    rerender();
    await waitFor(() => expect(mocks.listRuns).toHaveBeenLastCalledWith(
      expect.any(String), 2, 100, expect.objectContaining({ cursor: "page-2" }),
    ));
  });
});
