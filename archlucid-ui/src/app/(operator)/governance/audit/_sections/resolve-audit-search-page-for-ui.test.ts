import { describe, expect, it, vi } from "vitest";
import { resolveAuditSearchPageForUi } from "./resolve-audit-search-page-for-ui";

type DemoSampleAuditEvent =
  ReturnType<(typeof import("@/lib/demo-audit-sample-events"))["getDemoSampleAuditTrailEvents"]>[number];

const fixtures = vi.hoisted(() => ({
  preferCurated: false,
  sample: { eventId: "demo-event" } satisfies DemoSampleAuditEvent,
}));

vi.mock("@/lib/operator/operator-static-demo", () => ({ shouldMergeOperatorDemoAlertSample: () => true }));
vi.mock("@/lib/demo-audit-sample-events", () => ({
  getDemoSampleAuditTrailEvents: () => [fixtures.sample],
  shouldInjectDemoAuditSample: () => true,
  shouldPreferCuratedAuditTrailForBuyerShell: () => fixtures.preferCurated,
}));

const filters = { eventType: "", fromUtc: "", toUtc: "", correlationId: "", actorUserId: "", runId: "" };

describe("resolveAuditSearchPageForUi", () => {
  it("preserves the cursor on an empty initial page when live results can continue", () => {
    expect(resolveAuditSearchPageForUi({
      items: [], hasMore: true, nextCursor: "live-cursor", requestedTake: 200,
    }, filters)).toEqual({ events: [], hasMoreResults: true, auditNextCursor: "live-cursor" });
  });

  it("does not add a sample to a continuation, even in curated mode", () => {
    fixtures.preferCurated = true;
    try {
      expect(resolveAuditSearchPageForUi({
        items: [], hasMore: false, nextCursor: null, requestedTake: 200,
      }, filters, { continuation: true })).toEqual({ events: [], hasMoreResults: false, auditNextCursor: null });
    } finally {
      fixtures.preferCurated = false;
    }
  });

  it("keeps the demo sample on the eligible terminal initial page", () => {
    expect(resolveAuditSearchPageForUi({
      items: [], hasMore: false, nextCursor: null, requestedTake: 200,
    }, filters).events).toEqual([fixtures.sample]);
  });
});
