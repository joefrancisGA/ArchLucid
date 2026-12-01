import { describe, expect, it } from "vitest";

import { COMPARE_PACK_ASSIGNMENT_NONZERO_ONE_UNSEALED_NOT_LOAD_FAILURE_LINE } from "@/lib/architecture/compare-pack-assignment-nonzero-one-unsealed-not-load-failure-copy";
import { COMPARE_EXECUTION_MODE_NONZERO_ONE_UNSEALED_NOT_LOAD_FAILURE_LINE } from "@/lib/architecture/compare-execution-mode-nonzero-one-unsealed-not-load-failure-copy";

describe("score lift round179 pack execution batch honesty", () => {
  it("keeps pack and execution non-zero unsealed copy bounded", () => {
    expect(COMPARE_PACK_ASSIGNMENT_NONZERO_ONE_UNSEALED_NOT_LOAD_FAILURE_LINE).toMatch(/not a failed governance diff read/i);
    expect(COMPARE_EXECUTION_MODE_NONZERO_ONE_UNSEALED_NOT_LOAD_FAILURE_LINE).toMatch(
      /not a structural-execution-mode API failure/i,
    );
    expect(COMPARE_PACK_ASSIGNMENT_NONZERO_ONE_UNSEALED_NOT_LOAD_FAILURE_LINE.length).toBeLessThan(280);
    expect(COMPARE_EXECUTION_MODE_NONZERO_ONE_UNSEALED_NOT_LOAD_FAILURE_LINE.length).toBeLessThan(280);
  });
});
