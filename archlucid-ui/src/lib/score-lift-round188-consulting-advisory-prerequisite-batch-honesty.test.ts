import { describe, expect, it } from "vitest";

import { RUN_DETAIL_DELIVERABLES_BLOCKED_PREREQUISITE_SEAL_LINE } from "@/lib/runs/run-detail-deliverables-blocked-prerequisite-copy";
import { runCollateralExportBlockedBecauseUnsealed } from "@/lib/runs/run-collateral-sealed-manifest-guard";

describe("score lift round188 consulting advisory prerequisite batch honesty", () => {
  it("names seal for an unsealed consulting export without calling the download a failure", () => {
    expect(runCollateralExportBlockedBecauseUnsealed({ runId: "run-1", manifestVersion: null })).toBe(true);
    expect(RUN_DETAIL_DELIVERABLES_BLOCKED_PREREQUISITE_SEAL_LINE).toMatch(/not sealed/i);
    expect(RUN_DETAIL_DELIVERABLES_BLOCKED_PREREQUISITE_SEAL_LINE).toMatch(/not because the download failed/i);
  });
});
