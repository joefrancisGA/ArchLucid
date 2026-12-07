import { describe, expect, it } from "vitest";

import {
  canAssertScopedAbsence,
  hasUnresolvedEvidenceConflict,
  presentAnalysisCoverage,
} from "@/lib/analysis-coverage";

/** FND-116 UI negative control: mounted coverage must not present export-ready absence while conflict remains. */
describe("fnd116 mounted export negative controls", () => {
  it("blocks scoped absence and buyer export posture labels when historical replay still has a conflict", () => {
    const coverage = {
      state: "complete",
      freshness: "historical",
      canAssertAbsence: true,
      reasonCodes: ["unresolved_evidence_conflict"],
    };

    expect(hasUnresolvedEvidenceConflict(coverage)).toBe(true);
    expect(canAssertScopedAbsence(coverage)).toBe(false);
    expect(presentAnalysisCoverage(coverage).kind).toBe("needs-attention");
  });
});