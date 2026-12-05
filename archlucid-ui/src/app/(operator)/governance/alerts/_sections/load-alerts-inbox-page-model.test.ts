import { describe, expect, it, vi } from "vitest";

import { ALERTS_INBOX_ALL_STATUSES_VALUE, loadAlertsInboxPageModel } from "./load-alerts-inbox-page-model";

const fixtures = vi.hoisted(() => ({
  listAlertsCursor: vi.fn(),
  sample: { alertId: "sample-alert", status: "Open" },
}));

vi.mock("@/lib/api", () => ({ listAlertsCursor: fixtures.listAlertsCursor }));
vi.mock("@/lib/operator/operator-static-demo", () => ({
  shouldMergeOperatorDemoAlertSample: () => true,
  tryStaticDemoAlertInboxRow: () => fixtures.sample,
}));

describe("loadAlertsInboxPageModel", () => {
  it("preserves an inbox load failure when the sample cannot satisfy the requested filter", async () => {
    fixtures.listAlertsCursor.mockRejectedValueOnce(new Error("Inbox unavailable"));

    const model = await loadAlertsInboxPageModel({ status: "Resolved" });

    expect(model.items).toEqual([]);
    expect(model.usedDemoSample).toBe(false);
    expect(model.loadFailure?.message).toContain("Inbox unavailable");
  });

  it("does not substitute a demo alert on an empty continuation page", async () => {
    fixtures.listAlertsCursor.mockResolvedValueOnce({ items: [], nextCursor: null, hasMore: false });

    const model = await loadAlertsInboxPageModel({ status: "Open", cursor: "pagination-cursor" });

    expect(model.items).toEqual([]);
    expect(model.usedDemoSample).toBe(false);
  });

  it("preserves continuation metadata on an empty first page", async () => {
    fixtures.listAlertsCursor.mockResolvedValueOnce({ items: [], nextCursor: "next-page", hasMore: true });

    const model = await loadAlertsInboxPageModel({ status: "Open" });

    expect(model.items).toEqual([]);
    expect(model.hasMore).toBe(true);
    expect(model.nextCursor).toBe("next-page");
  });

  it("uses the labeled sample when the all-statuses filter allows it", async () => {
    fixtures.listAlertsCursor.mockRejectedValueOnce(new Error("Inbox unavailable"));

    const model = await loadAlertsInboxPageModel({ status: ALERTS_INBOX_ALL_STATUSES_VALUE });

    expect(model.items).toEqual([fixtures.sample]);
    expect(model.usedDemoSample).toBe(true);
    expect(model.loadFailure).toBeNull();
  });
});
