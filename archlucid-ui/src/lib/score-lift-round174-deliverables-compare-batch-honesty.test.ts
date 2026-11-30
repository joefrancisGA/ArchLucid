import { describe, expect, it } from "vitest";

import { COMPARE_QUALITY_DELTA_NONZERO_ONE_UNSEALED_NOT_LOAD_FAILURE_LINE } from "@/lib/architecture/compare-quality-delta-nonzero-one-unsealed-not-load-failure-copy";
import { RUN_DETAIL_DELIVERABLES_PRIMARY_EXPORT_FINALIZE_NOT_LOAD_FAILURE_LINE } from "@/lib/runs/run-detail-deliverables-primary-export-finalize-not-load-failure-copy";

describe("score lift round174 deliverables compare batch honesty", () => {
  it("keeps unsealed deliverable and compare delta copy bounded", () => {
    expect(RUN_DETAIL_DELIVERABLES_PRIMARY_EXPORT_FINALIZE_NOT_LOAD_FAILURE_LINE).toMatch(/not a failed/i);
    expect(COMPARE_QUALITY_DELTA_NONZERO_ONE_UNSEALED_NOT_LOAD_FAILURE_LINE).toMatch(/not a failed comparison read/i);
    expect(COMPARE_QUALITY_DELTA_NONZERO_ONE_UNSEALED_NOT_LOAD_FAILURE_LINE).toMatch(/not sealed/i);
  });
});
