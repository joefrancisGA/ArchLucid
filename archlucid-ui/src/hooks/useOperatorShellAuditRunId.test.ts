import { renderHook, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { OperatorShellAuditQueryProvider } from "@/components/operator/OperatorShellAuditQueryProvider";
import { useOperatorShellAuditRunId } from "@/hooks/useOperatorShellAuditRunId";

const route = vi.hoisted(() => ({ pathname: "/architecture/reviews/demo-run" }));

vi.mock("next/navigation", () => ({
  usePathname: () => route.pathname,
  useSearchParams: () => new URLSearchParams(window.location.search),
}));

vi.mock("@/components/WorkspaceActiveRunContext", () => ({
  useWorkspaceActiveRun: () => ({ activeRunId: "workspace-run-id" }),
}));

describe("useOperatorShellAuditRunId", () => {
  beforeEach(() => {
    route.pathname = "/architecture/reviews/demo-run";
    window.history.replaceState(null, "", route.pathname);
  });

  it("prefers runId from the committed query string", () => {
    window.history.replaceState(null, "", "/architecture/reviews/demo-run?runId=query-run-id");

    const { result } = renderHook(() => useOperatorShellAuditRunId());

    expect(result.current).toBe("query-run-id");
  });

  it("falls back to the pathname review id when the query omits runId", () => {
    const { result } = renderHook(() => useOperatorShellAuditRunId());

    expect(result.current).toBe("demo-run");
  });

  it.each([
    { nextSearch: "?runId=current-query-run", expected: "current-query-run" },
    { nextSearch: "", expected: "current-path-run" },
  ])("resolves the new review after a soft path change ($nextSearch)", ({ nextSearch, expected }) => {
    window.history.replaceState(null, "", route.pathname + "?runId=previous-query-run");
    const { result, rerender } = renderHook(() => useOperatorShellAuditRunId());
    expect(result.current).toBe("previous-query-run");

    route.pathname = "/architecture/reviews/current-path-run";
    window.history.pushState(null, "", route.pathname + nextSearch);
    rerender();

    expect(result.current).toBe(expected);
  });

  it("updates the audit run on a soft query-only replacement", () => {
    window.history.replaceState(null, "", route.pathname + "?runId=previous-review");
    const { result, rerender } = renderHook(() => useOperatorShellAuditRunId(), { wrapper: OperatorShellAuditQueryProvider });
    expect(result.current).toBe("previous-review");

    // A Next.js same-path replacement commits a query without changing the path or firing popstate.
    window.history.replaceState(null, "", route.pathname + "?runId=current-review");
    rerender();

    expect(result.current).toBe("current-review");

    window.history.replaceState(null, "", route.pathname);
    rerender();
    expect(result.current).toBe("demo-run");
  });

  it("updates from popstate without subscribing to useSearchParams", async () => {
    const { result } = renderHook(() => useOperatorShellAuditRunId());

    expect(result.current).toBe("demo-run");

    window.history.replaceState(null, "", "/architecture/reviews/demo-run?runId=popstate-run-id");
    window.dispatchEvent(new PopStateEvent("popstate"));

    await waitFor(() => {
      expect(result.current).toBe("popstate-run-id");
    });
  });
});
