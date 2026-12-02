import { describe, expect, it } from "vitest";

import { COMPARE_GATE_OUTCOME_NONZERO_ONE_UNSEALED_NOT_LOAD_FAILURE_LINE } from "@/lib/architecture/compare-gate-outcome-nonzero-one-unsealed-not-load-failure-copy";

describe("score lift round178 gate pipeline batch honesty", () => {
  it("keeps gate non-zero unsealed copy bounded", () => {
    expect(COMPARE_GATE_OUTCOME_NONZERO_ONE_UNSEALED_NOT_LOAD_FAILURE_LINE).toMatch(/not a failed gate read/i);
    expect(COMPARE_GATE_OUTCOME_NONZERO_ONE_UNSEALED_NOT_LOAD_FAILURE_LINE.length).toBeLessThan(280);
  });
});
