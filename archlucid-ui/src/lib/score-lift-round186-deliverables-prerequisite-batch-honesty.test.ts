import { describe, expect, it } from "vitest";

import { RUN_DETAIL_DELIVERABLES_BLOCKED_PREREQUISITE_SEAL_LINE } from "@/lib/runs/run-detail-deliverables-blocked-prerequisite-copy";

describe("score lift round186 deliverables prerequisite batch honesty", () => {
  it("names seal without calling the download a failure", () => {
    expect(RUN_DETAIL_DELIVERABLES_BLOCKED_PREREQUISITE_SEAL_LINE).toMatch(/not sealed/i);
    expect(RUN_DETAIL_DELIVERABLES_BLOCKED_PREREQUISITE_SEAL_LINE).toMatch(/not because the download failed/i);
    expect(RUN_DETAIL_DELIVERABLES_BLOCKED_PREREQUISITE_SEAL_LINE.length).toBeLessThan(220);
  });
});
