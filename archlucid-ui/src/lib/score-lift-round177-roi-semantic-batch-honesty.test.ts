import { describe, expect, it } from "vitest";

import { COMPARE_ROI_HEADLINE_NONZERO_ESTIMATES_ONE_UNSEALED_NOT_LOAD_FAILURE_LINE } from "@/lib/architecture/compare-roi-headline-nonzero-estimates-one-unsealed-not-load-failure-copy";

describe("score lift round177 roi semantic batch honesty", () => {
  it("keeps non-zero ROI unsealed copy bounded", () => {
    expect(COMPARE_ROI_HEADLINE_NONZERO_ESTIMATES_ONE_UNSEALED_NOT_LOAD_FAILURE_LINE).toMatch(/not a failed savings read/i);
    expect(COMPARE_ROI_HEADLINE_NONZERO_ESTIMATES_ONE_UNSEALED_NOT_LOAD_FAILURE_LINE.length).toBeLessThan(280);
  });
});
