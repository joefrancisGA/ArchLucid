import { describe, expect, it } from "vitest";

import { RUN_DETAIL_DELIVERABLES_BLOCKED_PREREQUISITE_SEAL_LINE } from "@/lib/runs/run-detail-deliverables-blocked-prerequisite-copy";
import { PACKAGE_PRINT_EXPORT_FINALIZE_NOT_LOAD_FAILURE_LINE } from "@/lib/exports/package-print-export-finalize-not-load-failure-copy";
import { REVIEW_MEETING_PACKET_EXPORT_FINALIZE_NOT_LOAD_FAILURE_LINE } from "@/lib/reviews/review-meeting-packet-export-finalize-not-load-failure-copy";

describe("score lift round195 meeting packet prerequisite batch honesty", () => {
  it("names seal before print and packet exports without calling them failed downloads", () => {
    expect(RUN_DETAIL_DELIVERABLES_BLOCKED_PREREQUISITE_SEAL_LINE).toMatch(/not sealed/i);
    expect(RUN_DETAIL_DELIVERABLES_BLOCKED_PREREQUISITE_SEAL_LINE).toMatch(/not because the download failed/i);
    expect(PACKAGE_PRINT_EXPORT_FINALIZE_NOT_LOAD_FAILURE_LINE).toMatch(/not a failed/i);
    expect(REVIEW_MEETING_PACKET_EXPORT_FINALIZE_NOT_LOAD_FAILURE_LINE).toMatch(/not a failed/i);
  });
});
