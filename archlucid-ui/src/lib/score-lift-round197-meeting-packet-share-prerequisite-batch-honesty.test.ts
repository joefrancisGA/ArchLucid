import { describe, expect, it } from "vitest";

import { REVIEW_MEETING_PACKET_WORKING_VIEW_NOT_PACKET_ARTIFACT_LINE } from "@/lib/reviews/review-meeting-packet-working-view-not-packet-artifact-copy";
import { SHARE_REVIEW_PACKAGE_UNSEALED_NOT_LOAD_FAILURE_LINE } from "@/lib/reviews/share-review-package-unsealed-not-load-failure-copy";
import { RUN_DETAIL_DELIVERABLES_BLOCKED_PREREQUISITE_SEAL_LINE } from "@/lib/runs/run-detail-deliverables-blocked-prerequisite-copy";

describe("score lift round197 meeting packet share prerequisite batch honesty", () => {
  it("labels working views and share review without calling them failed downloads", () => {
    expect(REVIEW_MEETING_PACKET_WORKING_VIEW_NOT_PACKET_ARTIFACT_LINE).toMatch(/not a sealed meeting-packet artifact/i);
    expect(SHARE_REVIEW_PACKAGE_UNSEALED_NOT_LOAD_FAILURE_LINE).toMatch(/not a failed/i);
    expect(RUN_DETAIL_DELIVERABLES_BLOCKED_PREREQUISITE_SEAL_LINE).toMatch(/not because the download failed/i);
  });
});
