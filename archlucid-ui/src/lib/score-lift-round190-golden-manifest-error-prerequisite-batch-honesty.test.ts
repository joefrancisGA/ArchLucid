import { describe, expect, it } from "vitest";

import { RUN_DETAIL_DELIVERABLES_BLOCKED_PREREQUISITE_FINALIZE_LINE } from "@/lib/runs/run-detail-deliverables-blocked-prerequisite-copy";

describe("score lift round190 golden manifest error prerequisite batch honesty", () => {
  it("names finalize without calling the export error a download failure", () => {
    expect(RUN_DETAIL_DELIVERABLES_BLOCKED_PREREQUISITE_FINALIZE_LINE).toMatch(/not finalized/i);
    expect(RUN_DETAIL_DELIVERABLES_BLOCKED_PREREQUISITE_FINALIZE_LINE).toMatch(/not because the download failed/i);
  });
});
