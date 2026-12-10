import { describe, expect, it } from "vitest";

import {
  formatRemediationPriorityReaderSurfaceSentence,
  REMEDIATION_PRIORITY_AUTHORITY_WITHHOLD_READER,
} from "@/lib/remediation-priority-reader-surface";

const suppressAuthority = {
  authorizesExecution: false,
  contractVersion: 1,
  pathFeasibilityStatus: "unknown",
  reasonCode: "coverage",
  reportingGate: "withhold",
  searchComplete: false,
  suppressAuthoritativeExposureClaims: true,
};

describe("formatRemediationPriorityReaderSurfaceSentence", () => {
  it("withholds factor clauses when path authority suppresses exposure claims", () => {
    const breakdown = JSON.stringify([{ factor: "InternetExposure", contribution: 0.8 }]);
    const sentence = formatRemediationPriorityReaderSurfaceSentence(breakdown, suppressAuthority);

    expect(sentence).toBe(REMEDIATION_PRIORITY_AUTHORITY_WITHHOLD_READER);
    expect(sentence).not.toContain("internet");
  });
});