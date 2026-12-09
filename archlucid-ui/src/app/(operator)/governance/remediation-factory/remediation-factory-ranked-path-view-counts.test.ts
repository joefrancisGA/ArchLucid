import { describe, expect, it } from "vitest";

import type { SecurityEvidencePathRankSummary } from "@/lib/security-evidence-path-types";

import {
  computeRemediationFactoryRankedPathViewCounts,
  remediationFactoryRankedPathViewFilteredCount,
} from "./remediation-factory-ranked-path-view-counts";

const baseRow = (overrides: Partial<SecurityEvidencePathRankSummary>): SecurityEvidencePathRankSummary => ({
  pathId: "path-1",
  snapshotId: "snap-1",
  rankOrder: 1,
  ruleVersion: "v1",
  technicalExposureScore: 0.5,
  privilegeDepthScore: 0.5,
  blastRadiusScore: 0.5,
  businessConsequenceScore: null,
  confidenceBandScore: 0.5,
  compositeSortScore: 0.5,
  explanationSummary: "summary",
  pathKind: "PrivilegePath",
  pathConfidenceBand: "HighlyLikely",
  computedUtc: "2026-01-01T00:00:00Z",
  relatedCutPoints: [],
  ...overrides,
});

describe("remediation-factory-ranked-path-view-counts", () => {
  it("counts filtered path views on the current page", () => {
    const counts = computeRemediationFactoryRankedPathViewCounts([
      baseRow({ pathKind: "ReachabilityPath" }),
      baseRow({ pathId: "path-2", pathKind: "PrivilegePath" }),
      baseRow({
        pathId: "path-3",
        pathKind: "NetworkPath",
        pathConfidenceBand: "InsufficientEvidence",
      }),
    ]);

    expect(counts.all).toBe(3);
    expect(counts.publicExposure).toBe(1);
    expect(counts.privilege).toBe(1);
    expect(counts.insufficientEvidence).toBe(1);
    expect(remediationFactoryRankedPathViewFilteredCount("privilege", counts)).toBe(1);
  });
it("keeps an insufficient-evidence reachability path out of public exposure", () => {
    const counts = computeRemediationFactoryRankedPathViewCounts([
      baseRow({
        pathId: "path-ie",
        pathKind: "IntendedReachability",
        pathConfidenceBand: "InsufficientEvidence",
      }),
      baseRow({
        pathId: "path-priv",
        pathKind: "Privilege",
        pathConfidenceBand: "InsufficientEvidence",
      }),
    ]);

    expect(counts.all).toBe(2);
    expect(counts.publicExposure).toBe(0);
    expect(counts.privilege).toBe(0);
    expect(counts.insufficientEvidence).toBe(2);
  });

  it("counts ai agent exposure paths from api flag", () => {
    const counts = computeRemediationFactoryRankedPathViewCounts([
      baseRow({ pathId: "path-ai", aiAgentExposure: true }),
      baseRow({ pathId: "path-other", aiAgentExposure: false }),
    ]);

    expect(counts.aiAgentExposure).toBe(1);
    expect(remediationFactoryRankedPathViewFilteredCount("ai-agent-exposure", counts)).toBe(1);
  });

  it("counts declared influence exposure paths from api flag", () => {
    const counts = computeRemediationFactoryRankedPathViewCounts([
      baseRow({ pathId: "path-influence", aiDeclaredInfluenceExposure: true }),
      baseRow({ pathId: "path-other", aiDeclaredInfluenceExposure: false }),
    ]);

    expect(counts.aiDeclaredInfluenceExposure).toBe(1);
    expect(remediationFactoryRankedPathViewFilteredCount("declared-influence-exposure", counts)).toBe(1);
  });

  it("counts retrieval store write exposure paths from api flag", () => {
    const counts = computeRemediationFactoryRankedPathViewCounts([
      baseRow({ pathId: "path-retrieval", aiRetrievalStoreWriteExposure: true }),
      baseRow({ pathId: "path-other", aiRetrievalStoreWriteExposure: false }),
    ]);

    expect(counts.retrievalStoreWriteExposure).toBe(1);
    expect(remediationFactoryRankedPathViewFilteredCount("retrieval-store-write-exposure", counts)).toBe(1);
  });
});
