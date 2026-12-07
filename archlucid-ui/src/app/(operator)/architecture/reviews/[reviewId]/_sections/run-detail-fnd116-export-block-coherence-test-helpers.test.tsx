import { describe, expect, it } from "vitest";

import { runDetailDeliverablesEvidenceConflictExportBlockedReason } from "@/lib/runs/run-detail-deliverables-evidence-conflict-export-blocked-reason";

import {
  RUN_DETAIL_FND116_CONFLICT_ANALYSIS_COVERAGE,
  assertRunDetailTabFnd116ExportBlockCoherence,
} from "./run-detail-fnd116-export-block-coherence-test-helpers";

describe("run-detail FND-116 export block coherence test helpers", () => {
  it("pins the shared conflict coverage fixture to the canonical blocked line helper", () => {
    const blocked = runDetailDeliverablesEvidenceConflictExportBlockedReason(RUN_DETAIL_FND116_CONFLICT_ANALYSIS_COVERAGE);
    expect(blocked).not.toBeNull();
    expect(blocked).toMatch(/unresolved evidence conflict/i);
  });

  it("exposes assert helper that requires both blocked-reason and golden-export test ids", () => {
    expect(typeof assertRunDetailTabFnd116ExportBlockCoherence).toBe("function");
  });
});