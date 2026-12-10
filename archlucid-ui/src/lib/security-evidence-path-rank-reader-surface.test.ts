import { describe, expect, it } from "vitest";

import { SECURITY_EVIDENCE_PATH_RANK_AUTHORITY_WITHHOLD_READER } from "@/lib/security-evidence-path-authority-display";
import { formatSecurityEvidencePathRankReaderSurfaceSentence } from "@/lib/security-evidence-path-rank-reader-surface";

describe("formatSecurityEvidencePathRankReaderSurfaceSentence", () => {
  it("withholds exposure reader clauses when authority suppresses claims", () => {
    const sentence = formatSecurityEvidencePathRankReaderSurfaceSentence(
      {
        technicalExposureScore: 0.9,
        privilegeDepthScore: 0.1,
        blastRadiusScore: 0.1,
        businessConsequenceScore: 0.1,
      },
      {
        authorizesExecution: false,
        contractVersion: 1,
        pathFeasibilityStatus: "unknown",
        reasonCode: "coverage",
        reportingGate: "withhold",
        searchComplete: false,
        suppressAuthoritativeExposureClaims: true,
      },
    );

    expect(sentence).toBe(SECURITY_EVIDENCE_PATH_RANK_AUTHORITY_WITHHOLD_READER);
    expect(sentence).not.toContain("Exposed on the network");
  });
});