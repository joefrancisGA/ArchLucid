import { describe, expect, it, vi } from "vitest";
import { fetchAlertsInboxPage } from "./alerts-inbox-query-fetch";

const fixtures = vi.hoisted(() => ({
  listAlertsCursor: vi.fn(),
  sample: { alertId: "sample-alert", status: "Open" },
}));

vi.mock("@/lib/api", () => ({ listAlertsCursor: fixtures.listAlertsCursor }));
vi.mock("@/lib/operator/operator-static-demo", () => ({
  shouldMergeOperatorDemoAlertSample: () => true,
  tryStaticDemoAlertInboxRow: () => fixtures.sample,
}));

describe("fetchAlertsInboxPage", () => {
  it("does not put a sample on an empty final page", async () => {
    fixtures.listAlertsCursor.mockResolvedValueOnce({ items: [], nextCursor: null, hasMore: false });

    expect(await fetchAlertsInboxPage("Open", "pagination-cursor")).toEqual({
      items: [], nextCursor: null, hasMore: false, loadFailure: null,
    });
  });

  it("preserves fetch failures when a sample cannot satisfy the selected filter", async () => {
    fixtures.listAlertsCursor.mockRejectedValueOnce(new Error("Inbox unavailable"));

    const data = await fetchAlertsInboxPage("Resolved", null);
    expect(data.items).toEqual([]);
    expect(data.loadFailure?.message).toContain("Inbox unavailable");
  });

  it("retains the demo sample when the unfiltered first page request fails", async () => {
    fixtures.listAlertsCursor.mockRejectedValueOnce(new Error("Inbox unavailable"));

    const data = await fetchAlertsInboxPage(null, null);
    expect(data.items).toEqual([fixtures.sample]);
    expect(data.loadFailure).toBeNull();
  });
});
