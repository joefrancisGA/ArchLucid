import { describe, expect, it } from "vitest";

import { SHAREABLE_REVIEW_LINK_UNSEALED_NOT_LOAD_FAILURE_LINE } from "@/lib/reviews/shareable-review-link-unsealed-not-load-failure-copy";
import { RUN_DETAIL_DELIVERABLES_BLOCKED_PREREQUISITE_SEAL_LINE } from "@/lib/runs/run-detail-deliverables-blocked-prerequisite-copy";

describe("score lift round198 shareable link prerequisite batch honesty", () => {
  it("names seal on the read-only share link without calling it a failed link request", () => {
    expect(SHAREABLE_REVIEW_LINK_UNSEALED_NOT_LOAD_FAILURE_LINE).toMatch(/not a failed/i);
    expect(RUN_DETAIL_DELIVERABLES_BLOCKED_PREREQUISITE_SEAL_LINE).toMatch(/not sealed/i);
  });
});
