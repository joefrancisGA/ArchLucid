import { describe, expect, it } from "vitest";

import { buildDemoPreviewTimelineRows } from "@/lib/demo-preview-timeline-present";

describe("demo-preview-timeline-present", () => {
  it.each([
    [true, "/architecture/reviews/review%20one/findings/finding%20one"],
    [false, "#artifact-evidence-graph"],
  ])("uses the finding link only when review detail is available (%s)", (isRunDetailAvailable, href) => {
    const [row] = buildDemoPreviewTimelineRows(
      [{
        eventId: "finding-snapshot",
        occurredUtc: "2026-01-10T09:15:22.000Z",
        eventType: "findings.snapshot",
        actorUserName: "Jordan Lee",
        correlationId: null,
      }],
      {
        runId: "review one",
        manifestId: null,
        primaryFindingId: "finding one",
        isRunDetailAvailable,
      },
    );

    expect(row?.action?.label).toBe("View findings");
    expect(row?.action?.href).toBe(href);
  });

  it("uses descriptive lifecycle action labels", () => {
    const rows = buildDemoPreviewTimelineRows(
      [
        {
          eventId: "1",
          occurredUtc: "2026-01-10T09:15:22.000Z",
          eventType: "RunStarted",
          actorUserName: "Jordan Lee",
          correlationId: null,
        },
        {
          eventId: "2",
          occurredUtc: "2026-01-31T21:52:06.000Z",
          eventType: "finalize.run",
          actorUserName: "Taylor Morgan",
          correlationId: null,
        },
      ],
      {
        runId: "customer-intake-modernization",
        manifestId: "manifest-1",
        isRunDetailAvailable: false,
      },
    );

    expect(rows[0]?.action?.label).toBe("Open review");
    expect(rows[1]?.action?.label).toBe("Open finalized review");
    expect(rows[0]?.action?.href).toBe("#artifact-signed-review-record");
  });
});
