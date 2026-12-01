import { describe, expect, it } from "vitest";

import {
  formatSecurityEvidencePathRankLead,
  formatSecurityEvidencePathRankOverallProse,
  formatSecurityEvidencePathRankNextStoredContext,
  formatSecurityEvidencePathRankDimensionLine,
  formatSecurityEvidencePathExplanationExecutiveSummary,
  formatSecurityEvidencePathExplanationCitedEvidenceLine,
  formatSecurityEvidencePathExplanationModelOutputRejectionLine,
  formatSecurityEvidencePathExplanationRecommendedChangeLine,
  listSecurityEvidencePathExplanationHypothesisLines,
  listSecurityEvidencePathRankDimensionLines,
  formatSecurityEvidencePathRankRuleLine,
} from "@/lib/security-evidence-path-rank-display";
import type { SecurityEvidencePathRankDetail } from "@/lib/security-evidence-path-types";

function baseRank(overrides: Partial<SecurityEvidencePathRankDetail>): SecurityEvidencePathRankDetail {
  return {
    pathId: "path-1",
    snapshotId: "snap-1",
    rankOrder: 1,
    ruleVersion: "1",
    technicalExposureScore: null,
    privilegeDepthScore: null,
    blastRadiusScore: null,
    businessConsequenceScore: null,
    confidenceBandScore: null,
    compositeSortScore: null,
    explanationSummary: "Rank explanation summary was not stored.",
    pathKind: "Privilege",
    pathConfidenceBand: "Probable",
    computedUtc: "2025-01-01T00:00:00Z",
    breakdownJson: "Rank breakdown was not stored.",
    dimensionProse: {
      technicalExposure: "",
      privilegeDepth: "",
      blastRadius: "",
      businessConsequence: "",
      confidenceBand: "",
      overall: "Overall prose from dimension store.",
    },
    nextStoredPathRankContext: "",
    ...overrides,
  };
}

describe("formatSecurityEvidencePathRankOverallProse", () => {
  it("returns trimmed overall prose when it is stored rank copy", () => {
    expect(formatSecurityEvidencePathRankOverallProse("  Overall prose from dimension store.  ")).toBe(
      "Overall prose from dimension store.",
    );
  });

  it("withholds not-stored and stored-empty overall dimension honesty", () => {
    expect(formatSecurityEvidencePathRankOverallProse("Overall rank prose was not stored.")).toBeNull();
    expect(formatSecurityEvidencePathRankOverallProse("Overall rank prose was not stored")).toBeNull();
    expect(formatSecurityEvidencePathRankOverallProse("Overall rank prose was stored empty.")).toBeNull();
    expect(formatSecurityEvidencePathRankOverallProse("   ")).toBeNull();
  });
});

describe("formatSecurityEvidencePathRankNextStoredContext", () => {
  it("returns trimmed next-stored rank context copy", () => {
    expect(formatSecurityEvidencePathRankNextStoredContext("  Context line.  ")).toBe("Context line.");
  });

  it("withholds not-stored and stored-empty next-stored rank context honesty", () => {
    expect(formatSecurityEvidencePathRankNextStoredContext("Next stored path rank context was not stored.")).toBeNull();
    expect(formatSecurityEvidencePathRankNextStoredContext("Next stored path rank context was not stored")).toBeNull();
    expect(formatSecurityEvidencePathRankNextStoredContext("Next stored path rank context was stored empty.")).toBeNull();
    expect(formatSecurityEvidencePathRankNextStoredContext("   ")).toBeNull();
  });
});


describe("formatSecurityEvidencePathRankDimensionLine", () => {
  it("returns formatted dimension prose when stored copy is present", () => {
    expect(formatSecurityEvidencePathRankDimensionLine("Blast radius", "Wide.")).toBe("Blast radius: Wide.");
  });

  it("withholds not-stored and stored-empty dimension prose honesty", () => {
    expect(formatSecurityEvidencePathRankDimensionLine("Technical exposure", "Technical exposure prose was not stored.")).toBeNull();
    expect(formatSecurityEvidencePathRankDimensionLine("Blast radius", "Blast radius prose was stored empty.")).toBeNull();
    expect(formatSecurityEvidencePathRankDimensionLine("Business consequence", "   ")).toBeNull();
  });
});



describe("formatSecurityEvidencePathExplanationExecutiveSummary", () => {
  it("returns trimmed explanation executive summary copy", () => {
    expect(formatSecurityEvidencePathExplanationExecutiveSummary("  Summary for the cited path.  ")).toBe(
      "Summary for the cited path.",
    );
  });

  it("withholds not-stored and stored-empty executive summary honesty", () => {
    expect(formatSecurityEvidencePathExplanationExecutiveSummary("Executive summary was not stored.")).toBeNull();
    expect(formatSecurityEvidencePathExplanationExecutiveSummary("Executive summary was stored empty.")).toBeNull();
    expect(formatSecurityEvidencePathExplanationExecutiveSummary("   ")).toBeNull();
  });
});

describe("listSecurityEvidencePathRankDimensionLines", () => {
  it("returns no rows when every dimension prose value was withheld", () => {
    expect(
      listSecurityEvidencePathRankDimensionLines([
        { key: "technicalExposure", label: "Technical exposure", value: "Technical exposure prose was not stored." },
        { key: "privilegeDepth", label: "Privilege depth", value: "   " },
        { key: "blastRadius", label: "Blast radius", value: "Blast radius prose was stored empty." },
      ]),
    ).toEqual([]);
  });

  it("keeps only dimensions with stored prose", () => {
    expect(
      listSecurityEvidencePathRankDimensionLines([
        { key: "blastRadius", label: "Blast radius", value: "Wide." },
        { key: "privilegeDepth", label: "Privilege depth", value: "Privilege depth prose was not stored." },
      ]),
    ).toEqual([{ key: "blastRadius", line: "Blast radius: Wide." }]);
  });
});


describe("listSecurityEvidencePathExplanationHypothesisLines", () => {
  it("withholds not-stored and stored-empty business impact hypothesis honesty", () => {
    expect(
      listSecurityEvidencePathExplanationHypothesisLines([
        "Business impact hypothesis was not stored.",
        "Impact was stored empty.",
        "Credential exposure could widen blast radius.",
      ]),
    ).toEqual(["Credential exposure could widen blast radius."]);
  });
});

describe("formatSecurityEvidencePathExplanationRecommendedChangeLine", () => {
  it("withholds recommended change omission honesty", () => {
    expect(formatSecurityEvidencePathExplanationRecommendedChangeLine("Recommended change was not stored.")).toBeNull();
  });

  it("prefixes stored recommended change copy", () => {
    expect(formatSecurityEvidencePathExplanationRecommendedChangeLine("Close public ingress.")).toBe(
      "Recommended change: Close public ingress.",
    );
  });
});


describe("formatSecurityEvidencePathExplanationModelOutputRejectionLine", () => {
  it("withholds stored-empty model output rejection honesty", () => {
    expect(formatSecurityEvidencePathExplanationModelOutputRejectionLine("Model output rejection was stored empty.")).toBeNull();
    expect(formatSecurityEvidencePathExplanationModelOutputRejectionLine("   ")).toBeNull();
  });

  it("returns trimmed supplemental rejection copy", () => {
    expect(
      formatSecurityEvidencePathExplanationModelOutputRejectionLine(
        "  Model cited hop-99 which is not on this path.  ",
      ),
    ).toBe("Model cited hop-99 which is not on this path.");
  });
});

describe("formatSecurityEvidencePathExplanationCitedEvidenceLine", () => {
  it("withholds the cited evidence line when no refs are present", () => {
    expect(formatSecurityEvidencePathExplanationCitedEvidenceLine([])).toBeNull();
    expect(formatSecurityEvidencePathExplanationCitedEvidenceLine(["  ", ""])).toBeNull();
  });

  it("lists trimmed cited evidence refs", () => {
    expect(formatSecurityEvidencePathExplanationCitedEvidenceLine([" hop-1 ", "hop-2"])).toBe(
      "Cited evidence: hop-1, hop-2",
    );
  });
});

describe("formatSecurityEvidencePathRankRuleLine", () => {
  it("returns trimmed rank rule copy", () => {
    expect(formatSecurityEvidencePathRankRuleLine("  SA09-rank-v1: rule line.  ")).toBe("SA09-rank-v1: rule line.");
  });

  it("withholds not-stored and stored-empty rank rule honesty", () => {
    expect(formatSecurityEvidencePathRankRuleLine("Rank explanation summary was not stored.")).toBeNull();
    expect(formatSecurityEvidencePathRankRuleLine("Rank explanation summary was not stored")).toBeNull();
    expect(formatSecurityEvidencePathRankRuleLine("Rank explanation summary was stored empty.")).toBeNull();
    expect(formatSecurityEvidencePathRankRuleLine("   ")).toBeNull();
  });
});

describe("formatSecurityEvidencePathRankLead", () => {
  it("falls back to overall dimension prose when summary is omission copy", () => {
    expect(formatSecurityEvidencePathRankLead(baseRank({}))).toBe("Overall prose from dimension store.");
  });

  it("falls back to overall dimension prose when summary omission copy omits the period", () => {
    expect(formatSecurityEvidencePathRankLead(baseRank({
      explanationSummary: "Rank explanation summary was not stored",
    }))).toBe("Overall prose from dimension store.");
  });

  it("falls back to overall dimension prose when summary is stored-empty honesty", () => {
    expect(formatSecurityEvidencePathRankLead(baseRank({
      explanationSummary: "Rank explanation summary was stored empty.",
    }))).toBe("Overall prose from dimension store.");
  });

  it("falls back to canonical rank lead when overall dimension prose is stored-empty honesty", () => {
    expect(formatSecurityEvidencePathRankLead(baseRank({
      dimensionProse: {
        ...baseRank({}).dimensionProse,
        overall: "Overall rank prose was stored empty.",
      },
    }))).toBe("Rank explanation was not stored.");
  });

  it("falls back to canonical rank lead when overall dimension prose is not-stored honesty", () => {
    expect(formatSecurityEvidencePathRankLead(baseRank({
      dimensionProse: {
        ...baseRank({}).dimensionProse,
        overall: "Overall rank prose was not stored.",
      },
    }))).toBe("Rank explanation was not stored.");
  });

  it("falls back to canonical rank lead when overall not-stored honesty omits the period", () => {
    expect(formatSecurityEvidencePathRankLead(baseRank({
      dimensionProse: {
        ...baseRank({}).dimensionProse,
        overall: "Overall rank prose was not stored",
      },
    }))).toBe("Rank explanation was not stored.");
  });
});
