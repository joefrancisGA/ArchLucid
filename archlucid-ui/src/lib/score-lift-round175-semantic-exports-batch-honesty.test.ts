import { describe, expect, it } from "vitest";

import { COMPARE_SEMANTIC_SUPPORT_BAND_NONZERO_ONE_UNSEALED_NOT_LOAD_FAILURE_LINE } from "@/lib/architecture/compare-semantic-support-band-nonzero-one-unsealed-not-load-failure-copy";
import { RUN_DETAIL_DELIVERABLES_SECONDARY_EXPORTS_FINALIZE_NOT_LOAD_FAILURE_LINE } from "@/lib/runs/run-detail-deliverables-secondary-exports-finalize-not-load-failure-copy";

describe("score lift round175 semantic exports batch honesty", () => {
  it("keeps semantic band and secondary export copy bounded", () => {
    expect(COMPARE_SEMANTIC_SUPPORT_BAND_NONZERO_ONE_UNSEALED_NOT_LOAD_FAILURE_LINE).toMatch(/not a failed comparison read/i);
    expect(COMPARE_SEMANTIC_SUPPORT_BAND_NONZERO_ONE_UNSEALED_NOT_LOAD_FAILURE_LINE.length).toBeLessThan(280);
    expect(RUN_DETAIL_DELIVERABLES_SECONDARY_EXPORTS_FINALIZE_NOT_LOAD_FAILURE_LINE).toMatch(/not a failed/i);
  });
});
