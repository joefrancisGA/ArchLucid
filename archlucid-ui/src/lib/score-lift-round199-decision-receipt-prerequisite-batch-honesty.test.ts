import { describe, expect, it } from "vitest";

import { DECISION_RECEIPT_EXPORT_UNSEALED_NOT_LOAD_FAILURE_LINE } from "@/lib/exports/decision-receipt-export-unsealed-not-load-failure-copy";
import { RUN_DETAIL_DELIVERABLES_BLOCKED_PREREQUISITE_SEAL_LINE } from "@/lib/runs/run-detail-deliverables-blocked-prerequisite-copy";

describe("score lift round199 decision receipt prerequisite batch honesty", () => {
  it("names seal on committed-run receipt export without calling it a failed download", () => {
    expect(DECISION_RECEIPT_EXPORT_UNSEALED_NOT_LOAD_FAILURE_LINE).toMatch(/not a failed/i);
    expect(RUN_DETAIL_DELIVERABLES_BLOCKED_PREREQUISITE_SEAL_LINE).toMatch(/not because the download failed/i);
  });
});
