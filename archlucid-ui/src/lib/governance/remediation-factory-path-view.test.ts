import { describe, expect, it } from "vitest";

import {
  remediationFactoryPathViewLabel,
  remediationFactorySelectedPathViewLine,
  resolveRemediationFactoryPathViewForRankedPath,
} from "@/lib/governance/remediation-factory-path-view";

describe("remediation-factory-path-view", () => {
  it("buckets ranked paths when the API stored a formatted confidence band label", () => {
    expect(
      resolveRemediationFactoryPathViewForRankedPath({
        pathKind: "IntendedReachability",
        pathConfidenceBand: "Stored band: Highly likely. Not a probability and not observed traffic.",
      }),
    ).toBe("public-exposure");
    expect(
      resolveRemediationFactoryPathViewForRankedPath({
        pathKind: "Privilege",
        pathConfidenceBand: "Highly likely",
      }),
    ).toBe("privilege");
  });


  it("maps ranked path kinds to path views", () => {
    expect(
      resolveRemediationFactoryPathViewForRankedPath({
        pathKind: "ReachabilityPath",
        pathConfidenceBand: "HighlyLikely",
      }),
    ).toBe("public-exposure");
    expect(
      resolveRemediationFactoryPathViewForRankedPath({
        pathKind: "PrivilegeEscalationPath",
        pathConfidenceBand: "HighlyLikely",
      }),
    ).toBe("privilege");
    expect(
      resolveRemediationFactoryPathViewForRankedPath({
        pathKind: "ReachabilityPath",
        pathConfidenceBand: "InsufficientEvidence",
      }),
    ).toBe("insufficient-evidence");
    expect(
      resolveRemediationFactoryPathViewForRankedPath({
        pathKind: "IntendedReachability",
        pathConfidenceBand: "Insufficient evidence",
      }),
    ).toBe("insufficient-evidence");
  });

  it("does not bucket ranked paths when the API stored a path-kind display label instead of the enum", () => {
    expect(
      resolveRemediationFactoryPathViewForRankedPath({
        pathKind: "Intended reachability. Observed reachability was not stored.",
        pathConfidenceBand: "HighlyLikely",
      }),
    ).toBe("all");
  });

  it("buckets ranked paths when the API stored a partial path-kind display prefix", () => {
    expect(
      resolveRemediationFactoryPathViewForRankedPath({
        pathKind: "Intended reachability",
        pathConfidenceBand: "HighlyLikely",
      }),
    ).toBe("public-exposure");
    expect(
      resolveRemediationFactoryPathViewForRankedPath({
        pathKind: "May access",
        pathConfidenceBand: "HighlyLikely",
      }),
    ).toBe("all");
  });

  it("does not bucket ranked paths into kind views when the confidence band is unrecognized", () => {
    expect(
      resolveRemediationFactoryPathViewForRankedPath({
        pathKind: "IntendedReachability",
        pathConfidenceBand: "Confidence band was not recognized.",
      }),
    ).toBe("all");
    expect(
      resolveRemediationFactoryPathViewForRankedPath({
        pathKind: "Privilege",
        pathConfidenceBand: "High",
      }),
    ).toBe("all");
  });

  it("does not bucket ranked paths into kind views when the confidence band was not stored", () => {
    expect(
      resolveRemediationFactoryPathViewForRankedPath({
        pathKind: "IntendedReachability",
        pathConfidenceBand: "Confidence band was not stored.",
      }),
    ).toBe("all");
    expect(
      resolveRemediationFactoryPathViewForRankedPath({
        pathKind: "Privilege",
        pathConfidenceBand: "Confidence band was stored empty.",
      }),
    ).toBe("all");
  });

  it("prefers ai agent exposure view when the ranked row is flagged", () => {
    expect(
      resolveRemediationFactoryPathViewForRankedPath({
        pathKind: "Privilege",
        pathConfidenceBand: "HighlyLikely",
        aiAgentExposure: true,
      }),
    ).toBe("ai-agent-exposure");
  });

  it("buckets retrieval store write exposure when only that flag is set", () => {
    expect(
      resolveRemediationFactoryPathViewForRankedPath({
        pathKind: "Privilege",
        pathConfidenceBand: "HighlyLikely",
        aiRetrievalStoreWriteExposure: true,
      }),
    ).toBe("retrieval-store-write-exposure");
  });

  it("buckets ai egress and declared influence exposure when flagged", () => {
    expect(
      resolveRemediationFactoryPathViewForRankedPath({
        pathKind: "Privilege",
        pathConfidenceBand: "HighlyLikely",
        aiEgressExposure: true,
      }),
    ).toBe("ai-egress-exposure");
    expect(
      resolveRemediationFactoryPathViewForRankedPath({
        pathKind: "Privilege",
        pathConfidenceBand: "HighlyLikely",
        aiDeclaredInfluenceExposure: true,
      }),
    ).toBe("declared-influence-exposure");
  });

  it("labels path views for operator copy", () => {
    expect(remediationFactoryPathViewLabel("public-exposure")).toBe("Public exposure");
    expect(remediationFactoryPathViewLabel("ai-agent-exposure")).toBe("AI agent exposure");
    expect(remediationFactoryPathViewLabel("retrieval-store-write-exposure")).toBe("Retrieval store write exposure");
    expect(remediationFactoryPathViewLabel("ai-egress-exposure")).toBe("AI egress exposure");
    expect(remediationFactoryPathViewLabel("declared-influence-exposure")).toBe("Declared influence exposure");
  });

  it("does not say a hidden path matches the view", () => {
    expect(remediationFactorySelectedPathViewLine("Public exposure", false)).toBe(
      "Path view: Public exposure. The selected path is not in the list below.",
    );
    expect(remediationFactorySelectedPathViewLine("Public exposure", true)).toBe(
      "Path view: Public exposure (matches selected path).",
    );
  });
});
