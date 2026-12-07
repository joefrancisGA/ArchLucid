import { describe, expect, it } from "vitest";

import {
  RUN_DETAIL_DELIVERABLES_EVIDENCE_CONFLICT_EXPORT_BLOCKED_LINE,
  runDetailDeliverablesEvidenceConflictExportBlockedReason,
} from "./run-detail-deliverables-evidence-conflict-export-blocked-reason";

describe("runDetailDeliverablesEvidenceConflictExportBlockedReason", () => {
  it("blocks primary deliverables export posture when analysis coverage records a conflict", () => {
    expect(
      runDetailDeliverablesEvidenceConflictExportBlockedReason({
        state: "complete",
        freshness: "historical",
        canAssertAbsence: true,
        reasonCodes: ["unresolved_evidence_conflict"],
      }),
    ).toBe(RUN_DETAIL_DELIVERABLES_EVIDENCE_CONFLICT_EXPORT_BLOCKED_LINE);
  });

  it("returns null when no conflict reason is present", () => {
    expect(
      runDetailDeliverablesEvidenceConflictExportBlockedReason({
        state: "complete",
        freshness: "historical",
        canAssertAbsence: true,
        reasonCodes: [],
      }),
    ).toBeNull();
  });
});