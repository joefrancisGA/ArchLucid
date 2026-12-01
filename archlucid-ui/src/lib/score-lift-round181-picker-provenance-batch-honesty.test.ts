import { describe, expect, it } from "vitest";

import { COMPARE_RUN_PICKER_SEAL_STATUS_UNSEALED_BADGE_LINE } from "@/lib/architecture/compare-run-picker-seal-status-unsealed-badge-copy";
import { COMPARE_PROVENANCE_DELTA_NONZERO_ONE_UNSEALED_NOT_LOAD_FAILURE_LINE } from "@/lib/architecture/compare-provenance-delta-nonzero-one-unsealed-not-load-failure-copy";

describe("score lift round181 picker provenance batch honesty", () => {
  it("keeps picker and provenance copy bounded", () => {
    expect(COMPARE_RUN_PICKER_SEAL_STATUS_UNSEALED_BADGE_LINE).toMatch(/Not sealed for compare/i);
    expect(COMPARE_PROVENANCE_DELTA_NONZERO_ONE_UNSEALED_NOT_LOAD_FAILURE_LINE).toMatch(/not a failed provenance read/i);
    expect(COMPARE_PROVENANCE_DELTA_NONZERO_ONE_UNSEALED_NOT_LOAD_FAILURE_LINE.length).toBeLessThan(280);
  });
});
