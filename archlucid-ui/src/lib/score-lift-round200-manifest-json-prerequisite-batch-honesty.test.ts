import { describe, expect, it } from "vitest";

import { MANIFEST_JSON_ACTIONS_UNSEALED_NOT_LOAD_FAILURE_LINE } from "@/lib/exports/manifest-json-actions-unsealed-not-load-failure-copy";
import { RUN_DETAIL_DELIVERABLES_BLOCKED_PREREQUISITE_SEAL_LINE } from "@/lib/runs/run-detail-deliverables-blocked-prerequisite-copy";

describe("score lift round200 manifest json prerequisite batch honesty", () => {
  it("names seal on review record JSON without calling download or copy a failure", () => {
    expect(MANIFEST_JSON_ACTIONS_UNSEALED_NOT_LOAD_FAILURE_LINE).toMatch(/not a failed/i);
    expect(RUN_DETAIL_DELIVERABLES_BLOCKED_PREREQUISITE_SEAL_LINE).toMatch(/not because the download failed/i);
  });
});
