import { describe, expect, it } from "vitest";

import { COMPARE_INSUFFICIENT_FINALIZED_PIPELINE_INCOMPLETE_NOT_LOAD_FAILURE_LINE } from "@/lib/architecture/compare-insufficient-finalized-pipeline-incomplete-not-load-failure-copy";
import { COMPARE_SPONSOR_LENS_ONE_UNSEALED_NOT_LOAD_FAILURE_LINE } from "@/lib/architecture/compare-sponsor-lens-one-unsealed-not-load-failure-copy";
import { COMPARE_VERDICT_ZERO_CHANGES_ONE_UNSEALED_NOT_LOAD_FAILURE_LINE } from "@/lib/architecture/compare-verdict-zero-changes-one-unsealed-not-load-failure-copy";

describe("score lift round185 compare sponsor insufficient batch honesty", () => {
  it("bounds new compare copy modules", () => {
    for (const line of [
      COMPARE_VERDICT_ZERO_CHANGES_ONE_UNSEALED_NOT_LOAD_FAILURE_LINE,
      COMPARE_SPONSOR_LENS_ONE_UNSEALED_NOT_LOAD_FAILURE_LINE,
      COMPARE_INSUFFICIENT_FINALIZED_PIPELINE_INCOMPLETE_NOT_LOAD_FAILURE_LINE,
    ]) {
      expect(line).toMatch(/not a failed/i);
      expect(line.length).toBeLessThan(280);
    }
  });
});
