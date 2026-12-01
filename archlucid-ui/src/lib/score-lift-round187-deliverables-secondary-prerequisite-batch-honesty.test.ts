import { describe, expect, it } from "vitest";

import { RUN_DETAIL_DELIVERABLES_BLOCKED_PREREQUISITE_FINALIZE_LINE } from "@/lib/runs/run-detail-deliverables-blocked-prerequisite-copy";

describe("score lift round187 deliverables secondary prerequisite batch honesty", () => {
  it("names finalize without calling the download a failure", () => {
    expect(RUN_DETAIL_DELIVERABLES_BLOCKED_PREREQUISITE_FINALIZE_LINE).toMatch(/not finalized/i);
    expect(RUN_DETAIL_DELIVERABLES_BLOCKED_PREREQUISITE_FINALIZE_LINE).toMatch(/not because the download failed/i);
    expect(RUN_DETAIL_DELIVERABLES_BLOCKED_PREREQUISITE_FINALIZE_LINE.length).toBeLessThan(220);
  });
});
