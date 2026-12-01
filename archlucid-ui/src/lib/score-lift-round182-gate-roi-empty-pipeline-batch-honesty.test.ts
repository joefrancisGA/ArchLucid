import { describe, expect, it } from "vitest";

import { COMPARE_VERDICT_PIPELINE_INCOMPLETE_NOT_LOAD_FAILURE_LINE } from "@/lib/architecture/compare-verdict-pipeline-incomplete-not-load-failure-copy";

describe("score lift round182 gate roi empty pipeline batch honesty", () => {
  it("keeps shared pipeline copy bounded for empty paths", () => {
    expect(COMPARE_VERDICT_PIPELINE_INCOMPLETE_NOT_LOAD_FAILURE_LINE).toMatch(/not a failed comparison read/i);
    expect(COMPARE_VERDICT_PIPELINE_INCOMPLETE_NOT_LOAD_FAILURE_LINE.length).toBeLessThan(280);
  });
});
