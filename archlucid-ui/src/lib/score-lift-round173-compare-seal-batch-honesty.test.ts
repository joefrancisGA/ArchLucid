import { describe, expect, it } from "vitest";

import { ARCHITECTURE_COMPARE_DELTA_COUNTS_TWO_SEALED_FOOTNOTE } from "@/lib/architecture/compare-delta-counts-two-sealed-footnote-copy";
import { COMPARE_VERDICT_ADD_REMOVE_TWO_SEALED_NOT_LOAD_FAILURE_LINE } from "@/lib/architecture/compare-verdict-add-remove-two-sealed-not-load-failure-copy";

describe("score lift round173 compare seal batch honesty", () => {
  it("keeps compare verdict count and add-remove discipline bounded", () => {
    expect(ARCHITECTURE_COMPARE_DELTA_COUNTS_TWO_SEALED_FOOTNOTE).toMatch(/two finalized/i);
    expect(COMPARE_VERDICT_ADD_REMOVE_TWO_SEALED_NOT_LOAD_FAILURE_LINE).toMatch(/not.*load failure/i);
  });
});
