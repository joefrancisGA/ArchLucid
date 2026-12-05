import { act, renderHook } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import type { AuditEvent } from "@/lib/api";

import { useAuditPageSearch } from "./use-audit-page-search";

const searchParams = new URLSearchParams({ from: "2026-10-01T00:00", to: "2026-10-31T23:59" });
const router = { replace: vi.fn() };

vi.mock("next/navigation", () => ({
  usePathname: () => "/governance/audit",
  useRouter: () => router,
  useSearchParams: () => searchParams,
}));

vi.mock("./use-audit-page-search-query", async () => {
  const { useState } = await import("react");

  return {
    useAuditPageSearchQuery: () => {
      const [events, setEvents] = useState<AuditEvent[]>([]);
      return {
        events,
        runSearchForFilters: async () => setEvents([{ eventId: "event-1" } as AuditEvent]),
      };
    },
  };
});

describe("useAuditPageSearch", () => {
  it("preserves the operator's date range when results arrive", async () => {
    const { result } = renderHook(() =>
      useAuditPageSearch({ eventTypes: [], typesLoadFailure: null }, true),
    );
    const from = result.current.fromUtc;
    const to = result.current.toUtc;
    expect(from).toBe("2026-10-01T00:00");
    expect(to).toBe("2026-10-31T23:59");

    await act(() => result.current.runSearchForFilters(result.current.currentFilters()));

    expect(result.current.events.map((event) => event.eventId)).toEqual(["event-1"]);
    expect(result.current.fromUtc).toBe(from);
    expect(result.current.toUtc).toBe(to);
  });
});
