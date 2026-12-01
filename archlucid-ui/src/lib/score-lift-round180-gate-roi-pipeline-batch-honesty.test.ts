import { describe, expect, it } from "vitest";

import { COMPARE_VERDICT_PIPELINE_INCOMPLETE_NOT_LOAD_FAILURE_LINE } from "@/lib/architecture/compare-verdict-pipeline-incomplete-not-load-failure-copy";

describe("score lift round180 gate roi pipeline batch honesty", () => {
  it("keeps shared pipeline-incomplete copy bounded", () => {
    expect(COMPARE_VERDICT_PIPELINE_INCOMPLETE_NOT_LOAD_FAILURE_LINE).toMatch(/not a failed comparison read/i);
    expect(COMPARE_VERDICT_PIPELINE_INCOMPLETE_NOT_LOAD_FAILURE_LINE.length).toBeLessThan(280);
  });
});
