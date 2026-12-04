import { renderHook, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { useOperatorShellAuditRunId } from "@/hooks/useOperatorShellAuditRunId";

const route = vi.hoisted(() => ({ pathname: "/architecture/reviews/demo-run" }));

vi.mock("next/navigation", () => ({
  usePathname: () => route.pathname,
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
