import { describe, expect, it, vi, beforeEach } from "vitest";

import { listRecentGovernanceBypassAuditEvents } from "./list-recent-governance-bypass-audit-events";

const searchAuditEvents = vi.fn();

vi.mock("@/lib/api", () => ({
  searchAuditEvents: (...args: unknown[]) => searchAuditEvents(...args),
}));

describe("listRecentGovernanceBypassAuditEvents", () => {
  beforeEach(() => {
    searchAuditEvents.mockReset();
  });

  it("queries GovernanceBypassInvoked events for the rolling window", async () => {
    searchAuditEvents.mockResolvedValue({
      items: [{ eventId: "evt-1" }],
      hasMore: false,
      nextCursor: null,
      requestedTake: 25,
    });

    const events = await listRecentGovernanceBypassAuditEvents({ days: 30, take: 25 });

    expect(events).toHaveLength(1);
    const call = searchAuditEvents.mock.calls[0]?.[0] as {
      eventType: string;
      take: number;
      fromUtc: string;
      toUtc: string;
    };

    expect(call.eventType).toBe("GovernanceBypassInvoked");
    expect(call.take).toBe(25);
    expect(Date.parse(call.toUtc)).toBeGreaterThan(Date.parse(call.fromUtc));
  });

  it("honors custom rolling window and take", async () => {
    searchAuditEvents.mockResolvedValue({
      items: [],
      hasMore: false,
      nextCursor: null,
      requestedTake: 5,
    });

    await listRecentGovernanceBypassAuditEvents({ days: 7, take: 5 });

    expect(searchAuditEvents).toHaveBeenCalledWith(
      expect.objectContaining({
        take: 5,
      }),
    );
  });
});
