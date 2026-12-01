import { describe, expect, it } from "vitest";

import { COMPARE_VERDICT_SUMMARY_ONE_UNSEALED_NOT_LOAD_FAILURE_LINE } from "@/lib/architecture/compare-verdict-summary-one-unsealed-not-load-failure-copy";

describe("score lift round184 compare verdict chrome batch honesty", () => {
  it("bounds verdict summary unsealed copy", () => {
    expect(COMPARE_VERDICT_SUMMARY_ONE_UNSEALED_NOT_LOAD_FAILURE_LINE).toMatch(/not a failed comparison read/i);
    expect(COMPARE_VERDICT_SUMMARY_ONE_UNSEALED_NOT_LOAD_FAILURE_LINE.length).toBeLessThan(280);
  });
});
