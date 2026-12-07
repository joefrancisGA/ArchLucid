import { describe, expect, it } from "vitest";

import {
  analysisCoverageDetails,
  canAssertScopedAbsence,
  hasUnresolvedConflictRow,
  PARTIAL_INVENTORY_EVIDENCE_NOTICE,
  presentAnalysisCoverage,
  readAnalysisCoverage,
  UNRESOLVED_EVIDENCE_CONFLICT,
} from "./analysis-coverage";

describe("analysis coverage", () => {
  it("fails closed for older and contradictory responses", () => {
    expect(readAnalysisCoverage({ enginesSucceeded: 1 })).toBeNull();
    expect(canAssertScopedAbsence({ state: "complete", freshness: "stale", canAssertAbsence: true })).toBe(false);
    expect(canAssertScopedAbsence({ state: "incomplete", freshness: "historical", canAssertAbsence: true })).toBe(false);
    expect(presentAnalysisCoverage(undefined).label).toBe("Coverage unverified");
  });

  it("detects mounted resource coverage rows that carry the shared conflict reason", () => {
    expect(hasUnresolvedConflictRow({
      schema: 1,
      state: "incomplete",
      evidenceArtifactId: "artifact",
      counts: {},
      omittedRows: 0,
      rows: [{
        resourceId: "res-1",
        resourceName: "storage",
        resourceType: "Microsoft.Storage/storageAccounts",
        dimension: "AllowBlobPublicAccess",
        state: "inconclusive",
        reason: UNRESOLVED_EVIDENCE_CONFLICT,
        findingCount: null,
        engine: null,
        engineRevision: null,
      }],
    })).toBe(true);
  });

  it("does not let a favorable coverage flag override a recorded conflict", () => {
    const coverage = readAnalysisCoverage({
      analysisCoverage: {
        state: "complete",
        freshness: "historical",
        canAssertAbsence: true,
        reasonCodes: ["unresolved_evidence_conflict"],
      },
    });

    expect(canAssertScopedAbsence(coverage)).toBe(false);
    expect(presentAnalysisCoverage(coverage).label).toBe("Evidence conflict unresolved");
  });

  it("shows bounded evidence gaps and recovery independently", () => {
    expect(analysisCoverageDetails({
      state: "failed", freshness: "stale", recovery: "retry_exhausted",
      missingSources: ["path_engines", "private-provider-text", "path_engines"],
    })).toEqual(["Coverage gaps include path engines.", "Analysis exhausted its retry budget."]);
  });

  it("labels a historical scoped success and retry exhaustion separately", () => {
    const verified = { state: "complete", freshness: "historical", canAssertAbsence: true };
    expect(canAssertScopedAbsence(verified)).toBe(true);
    expect(presentAnalysisCoverage(verified).label).toBe("Historical coverage complete");
    expect(presentAnalysisCoverage({ state: "failed", recovery: "retry_exhausted" }).label).toBe("Retry budget exhausted");
  });

  it("uses the diagram export qualifier when inventory coverage is incomplete", () => {
    expect(analysisCoverageDetails({ state: "incomplete", missingSources: ["inventory_capture"] }))
      .toEqual(["Coverage gaps include inventory capture.", PARTIAL_INVENTORY_EVIDENCE_NOTICE]);
    expect(analysisCoverageDetails({ state: "complete", freshness: "historical", canAssertAbsence: true }))
      .not.toContain(PARTIAL_INVENTORY_EVIDENCE_NOTICE);
  });
});
