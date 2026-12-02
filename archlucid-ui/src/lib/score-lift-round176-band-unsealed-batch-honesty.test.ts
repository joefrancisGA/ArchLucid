import { describe, expect, it } from "vitest";

import { COMPARE_CLASSIFICATION_BAND_NONZERO_ONE_UNSEALED_NOT_LOAD_FAILURE_LINE } from "@/lib/architecture/compare-classification-band-nonzero-one-unsealed-not-load-failure-copy";
import { COMPARE_TREATMENT_BAND_NONZERO_ONE_UNSEALED_NOT_LOAD_FAILURE_LINE } from "@/lib/architecture/compare-treatment-band-nonzero-one-unsealed-not-load-failure-copy";

describe("score lift round176 band unsealed batch honesty", () => {
  it("keeps classification and treatment unsealed copy bounded", () => {
    expect(COMPARE_CLASSIFICATION_BAND_NONZERO_ONE_UNSEALED_NOT_LOAD_FAILURE_LINE).toMatch(/not a failed comparison read/i);
    expect(COMPARE_TREATMENT_BAND_NONZERO_ONE_UNSEALED_NOT_LOAD_FAILURE_LINE).toMatch(/not a failed comparison read/i);
    expect(COMPARE_CLASSIFICATION_BAND_NONZERO_ONE_UNSEALED_NOT_LOAD_FAILURE_LINE.length).toBeLessThan(320);
    expect(COMPARE_TREATMENT_BAND_NONZERO_ONE_UNSEALED_NOT_LOAD_FAILURE_LINE.length).toBeLessThan(320);
  });
});
