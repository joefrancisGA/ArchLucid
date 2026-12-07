import { describe, expect, it } from "vitest";

import {
  ADVISORY_SCANS_DISP_ACTION_PARAM,
  ADVISORY_SCANS_DISP_REC_ID_PARAM,
  advisoryScansDispositionConfirmHrefFromSearch,
} from "@/lib/advisory/advisory-scans-disposition-confirm-url";

describe("advisoryScansDispositionConfirmHrefFromSearch stale disposition params", () => {
  it("drops dispRecId and dispAction when confirm state is cleared", () => {
    const href = advisoryScansDispositionConfirmHrefFromSearch(
      "tab=scans&runId=run-1&dispRecId=stale&dispAction=reject",
      { recommendationId: null, action: null },
    );

    const params = new URLSearchParams(href.split("?")[1] ?? "");

    expect(params.get("runId")).toBe("run-1");
    expect(params.get(ADVISORY_SCANS_DISP_REC_ID_PARAM)).toBeNull();
    expect(params.get(ADVISORY_SCANS_DISP_ACTION_PARAM)).toBeNull();
  });
});