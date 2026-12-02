import { describe, expect, it } from "vitest";

import { RUN_DETAIL_DELIVERABLES_BLOCKED_PREREQUISITE_SEAL_LINE } from "@/lib/runs/run-detail-deliverables-blocked-prerequisite-copy";
import { PACKAGE_PRINT_BODY_UNSEALED_NOT_SEALED_RECORD_LINE } from "@/lib/exports/package-print-body-unsealed-not-sealed-record-copy";
import { PACKAGE_PRINT_EXPORT_FINALIZE_NOT_LOAD_FAILURE_LINE } from "@/lib/exports/package-print-export-finalize-not-load-failure-copy";

describe("score lift round196 package print body prerequisite batch honesty", () => {
  it("names seal on the printable body without calling it a failed print request", () => {
    expect(RUN_DETAIL_DELIVERABLES_BLOCKED_PREREQUISITE_SEAL_LINE).toMatch(/not sealed/i);
    expect(PACKAGE_PRINT_EXPORT_FINALIZE_NOT_LOAD_FAILURE_LINE).toMatch(/not a failed/i);
    expect(PACKAGE_PRINT_BODY_UNSEALED_NOT_SEALED_RECORD_LINE).toMatch(/not the sealed architecture package/i);
  });
});
