import { describe, expect, it } from "vitest";

import { RUN_DETAIL_DELIVERABLES_EVIDENCE_CONFLICT_EXPORT_BLOCKED_LINE, runDetailDeliverablesEvidenceConflictExportBlockedReason } from "./run-detail-deliverables-evidence-conflict-export-blocked-reason";

const conflictCoverage = {
  reasonCodes: ["unresolved_evidence_conflict"],
  evidenceArtifactId: "snap-1",
};

const clearCoverage = {
  reasonCodes: [] as string[],
  evidenceArtifactId: "snap-1",
  state: "complete",
};

describe("FND-116 deliverables export block coherence", () => {
  it("returns the shared blocked line for unresolved evidence conflict (artifacts + create-home consumers)", () => {
    const blocked = runDetailDeliverablesEvidenceConflictExportBlockedReason(conflictCoverage);

    expect(blocked).toBe(RUN_DETAIL_DELIVERABLES_EVIDENCE_CONFLICT_EXPORT_BLOCKED_LINE);
  });

  it("does not block deliverables when coverage is complete without conflict (negative control)", () => {
    expect(runDetailDeliverablesEvidenceConflictExportBlockedReason(clearCoverage)).toBeNull();
    expect(runDetailDeliverablesEvidenceConflictExportBlockedReason(null)).toBeNull();
    expect(runDetailDeliverablesEvidenceConflictExportBlockedReason(undefined)).toBeNull();
  });
});