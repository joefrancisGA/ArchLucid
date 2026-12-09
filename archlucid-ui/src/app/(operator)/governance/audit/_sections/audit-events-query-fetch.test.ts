import { beforeEach, describe, expect, it, vi } from "vitest";

import { searchAuditEvents } from "@/lib/api";

import { AUDIT_PAGE_SIZE } from "./audit-page-helpers";
import { auditFiltersToQueryRecord, fetchAuditEventsSearch } from "./audit-events-query-fetch";

vi.mock("@/lib/api", () => ({
  searchAuditEvents: vi.fn(async () => ({
    items: [],
    hasMore: false,
    nextCursor: null,
  })),
}));

describe("auditFiltersToQueryRecord", () => {
  it("trims whitespace from free-text filter fields", () => {
    expect(
      auditFiltersToQueryRecord({
        eventType: "Run.Started",
        fromUtc: "",
        toUtc: "",
        correlationId: "  corr-1  ",
        actorUserId: "  actor-1  ",
        runId: "  run-1  ",
      }),
    ).toEqual({
      eventType: "Run.Started",
      fromUtc: "",
      toUtc: "",
      correlationId: "corr-1",
      actorUserId: "actor-1",
      runId: "run-1",
    });
  });
});

describe("fetchAuditEventsSearch", () => {
  beforeEach(() => {
    vi.mocked(searchAuditEvents).mockClear();
  });

  it("includes runId in search payload when review filter is set", async () => {
    const reviewId = "853472cf-81fa-4314-9679-1ab0f9ae6524";

    await fetchAuditEventsSearch({
      eventType: "",
      fromUtc: "",
      toUtc: "",
      correlationId: "",
      actorUserId: "",
      runId: reviewId,
    });

    expect(searchAuditEvents).toHaveBeenCalledWith(
      expect.objectContaining({
        runId: reviewId,
      }),
    );
  });

  it("omits blank filters, normalizes dates, passes cursor and page size", async () => {
    const cursor = "cursor-abc";

    await fetchAuditEventsSearch(
      {
        eventType: "",
        fromUtc: "2026-01-15",
        toUtc: "2026-01-16",
        correlationId: "  ",
        actorUserId: "actor-9",
        runId: "  ",
      },
      cursor,
    );

    expect(searchAuditEvents).toHaveBeenCalledWith({
      fromUtc: new Date(Date.UTC(2026, 0, 15)).toISOString(),
      toUtc: new Date(Date.UTC(2026, 0, 16)).toISOString(),
      cursor,
      actorUserId: "actor-9",
      take: AUDIT_PAGE_SIZE,
    });
    expect(searchAuditEvents).not.toHaveBeenCalledWith(
      expect.objectContaining({
        correlationId: expect.anything(),
        runId: expect.anything(),
      }),
    );
  });

  it("passes eventType when filter is non-empty", async () => {
    await fetchAuditEventsSearch({
      eventType: "Run.Started",
      fromUtc: "",
      toUtc: "",
      correlationId: "",
      actorUserId: "",
      runId: "",
    });

    expect(searchAuditEvents).toHaveBeenCalledWith(
      expect.objectContaining({
        eventType: "Run.Started",
        take: AUDIT_PAGE_SIZE,
      }),
    );
  });
});