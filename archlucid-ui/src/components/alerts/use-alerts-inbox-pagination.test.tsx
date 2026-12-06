import { act, renderHook } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { useAlertsInboxPagination } from "./use-alerts-inbox-pagination";

const navigation = vi.hoisted(() => {
  const replace = vi.fn<(href: string, options: { scroll: boolean }) => void>();
  return { search: new URLSearchParams(), router: { replace } };
});

vi.mock("next/navigation", () => ({
  useRouter: () => navigation.router,
  useSearchParams: () => navigation.search,
}));

vi.mock("@/app/(operator)/governance/alerts/_sections/load-alerts-inbox-page-model", () => ({
  ALERTS_INBOX_ALL_STATUSES_VALUE: "__all__",
}));

describe("useAlertsInboxPagination", () => {
  beforeEach(() => {
    navigation.search = new URLSearchParams("runId=review");
    navigation.router.replace.mockClear();
  });

  it("preserves page history while the router catches up", () => {
    const { result, rerender } = renderHook(() => useAlertsInboxPagination(null));

    act(() => result.current.goNextPage("cursor-2"));
    expect(result.current).toMatchObject({ page: 2, cursor: "cursor-2" });
    expect(navigation.router.replace).toHaveBeenLastCalledWith(
      "/governance/alerts?runId=review&cursor=cursor-2",
      { scroll: false },
    );

    navigation.search = new URLSearchParams("runId=review&cursor=cursor-2");
    rerender();

    act(() => result.current.goNextPage("cursor-3"));
    expect(result.current).toMatchObject({ page: 3, cursor: "cursor-3" });

    navigation.search = new URLSearchParams("runId=review&cursor=cursor-3");
    rerender();
    expect(result.current).toMatchObject({ page: 3, cursor: "cursor-3" });

    act(() => result.current.goPreviousPage());
    expect(result.current).toMatchObject({ page: 2, cursor: "cursor-2" });
    expect(navigation.router.replace).toHaveBeenCalledTimes(3);
    expect(navigation.router.replace).toHaveBeenLastCalledWith(
      "/governance/alerts?runId=review&cursor=cursor-2",
      { scroll: false },
    );
  });

  it("uses the external cursor when the URL changes status and cursor together", () => {
    const { result, rerender } = renderHook(() => useAlertsInboxPagination(null));

    navigation.search = new URLSearchParams("status=Resolved&cursor=from-link");
    rerender();

    expect(result.current).toMatchObject({
      status: "Resolved", page: 2, cursor: "from-link", canGoPrevious: true,
    });
    expect(navigation.router.replace).not.toHaveBeenCalled();
  });

  it("keeps a local status selection while waiting and clears the previous filter's history", () => {
    navigation.search = new URLSearchParams("runId=review&cursor=cursor-2");
    const { result, rerender } = renderHook(() => useAlertsInboxPagination(null));

    act(() => result.current.changeStatusFilter("Resolved"));
    expect(result.current).toMatchObject({ status: "Resolved", page: 1, cursor: "" });
    expect(navigation.router.replace).toHaveBeenLastCalledWith(
      "/governance/alerts?runId=review&status=Resolved",
      { scroll: false },
    );

    navigation.search = new URLSearchParams("runId=review&status=Resolved");
    rerender();
    expect(result.current).toMatchObject({ status: "Resolved", page: 1, cursor: "" });
  });

  it("clears the old filter's history when severity changes with a cursor in the URL", () => {
    navigation.search = new URLSearchParams("cursor=cursor-2");
    const { result, rerender } = renderHook(() => useAlertsInboxPagination(null));

    act(() => result.current.goNextPage("cursor-3"));
    navigation.search = new URLSearchParams("cursor=cursor-3");
    rerender();

    navigation.search = new URLSearchParams("severity=High&cursor=cursor-3");
    rerender();
    expect(result.current).toMatchObject({ page: 2, cursor: "cursor-3" });

    act(() => result.current.goPreviousPage());
    expect(result.current).toMatchObject({ page: 1, cursor: "" });
    expect(navigation.router.replace).toHaveBeenLastCalledWith("/governance/alerts?severity=High", {
      scroll: false,
    });
  });
});
