import { describe, expect, it } from "vitest";

import { remediationFactoryCutsForRankedPage } from "@/lib/remediation-factory/remediation-factory-page-cut-points";
import type {
  SecurityEvidencePathCutPoint,
  SecurityEvidencePathRankSummary,
} from "@/lib/security-evidence-path-types";

function cut(cutPointId: string): SecurityEvidencePathCutPoint {
  return {
    cutPointId,
    cutKind: "Node",
    cutOrder: 1,
    fromNodeLabel: null,
    toNodeLabel: null,
    edgeType: null,
    explanationSummary: "summary",
    suggestedPatternKey: null,
    operationalCostClass: "Unknown",
    pathsCollapsedCount: 1,
    leverageScore: 1,
    collapsedPathIds: [],
  };
}

function item(relatedCutPoints: readonly SecurityEvidencePathCutPoint[]): SecurityEvidencePathRankSummary {
  return { relatedCutPoints } as SecurityEvidencePathRankSummary;
}

describe("remediationFactoryCutsForRankedPage", () => {
  it("lists cuts stored on the ranked page when the snapshot top list is empty", () => {
    const stored = cut("cut-on-page");
    const listed = remediationFactoryCutsForRankedPage({
      items: [item([stored])],
      topCutPoints: [],
    });

    expect(listed.map((entry) => entry.cutPointId)).toEqual(["cut-on-page"]);
  });

  it("keeps the higher-leverage cut first and drops a duplicate", () => {
    const low = { ...cut("cut-low"), leverageScore: 1, cutOrder: 1 };
    const high = { ...cut("cut-high"), leverageScore: 9, cutOrder: 2 };
    const listed = remediationFactoryCutsForRankedPage({
      items: [item([low, high]), item([high])],
      topCutPoints: [],
    });

    expect(listed.map((entry) => entry.cutPointId)).toEqual(["cut-high", "cut-low"]);
  });

  it("prefers the higher-leverage payload when the same cut point id appears on multiple ranked paths", () => {
    const stale = { ...cut("cut-shared"), leverageScore: 1, explanationSummary: "stale" };
    const current = { ...cut("cut-shared"), leverageScore: 9, explanationSummary: "current" };
    const listed = remediationFactoryCutsForRankedPage({
      items: [item([stale]), item([current])],
      topCutPoints: [],
    });

    expect(listed).toHaveLength(1);
    expect(listed[0]?.leverageScore).toBe(9);
    expect(listed[0]?.explanationSummary).toBe("current");
  });

  it("unions collapsed path ids when the same cut point id appears on multiple ranked paths", () => {
    const first = { ...cut("cut-shared"), leverageScore: 5, collapsedPathIds: ["path-a"] };
    const second = { ...cut("cut-shared"), leverageScore: 5, collapsedPathIds: ["path-b"] };
    const listed = remediationFactoryCutsForRankedPage({
      items: [item([first]), item([second])],
      topCutPoints: [],
    });

    expect(listed).toHaveLength(1);
    expect(listed[0]?.collapsedPathIds).toEqual(["path-a", "path-b"]);
  });

  it("unions collapsed path ids when a higher-leverage duplicate arrives later", () => {
    const stale = { ...cut("cut-shared"), leverageScore: 1, collapsedPathIds: ["path-a"] };
    const current = { ...cut("cut-shared"), leverageScore: 9, collapsedPathIds: ["path-b"] };
    const listed = remediationFactoryCutsForRankedPage({
      items: [item([stale]), item([current])],
      topCutPoints: [],
    });

    expect(listed[0]?.leverageScore).toBe(9);
    expect(listed[0]?.collapsedPathIds).toEqual(["path-b", "path-a"]);
  });

  it("builds top cuts from only the ranked rows provided in items", () => {
    const privilegeCut = cut("cut-privilege");
    const otherCut = cut("cut-other");
    const full = remediationFactoryCutsForRankedPage({
      items: [item([privilegeCut]), item([otherCut])],
      topCutPoints: [],
    });
    const scoped = remediationFactoryCutsForRankedPage({
      items: [item([privilegeCut])],
      topCutPoints: [],
    });

    expect(full.map((entry) => entry.cutPointId)).toEqual(["cut-other", "cut-privilege"]);
    expect(scoped.map((entry) => entry.cutPointId)).toEqual(["cut-privilege"]);
  });

  it("skips snapshot top cuts when the ranked rows are scoped without page cuts", () => {
    const snapshotCut = cut("cut-snapshot");
    const listed = remediationFactoryCutsForRankedPage(
      { items: [], topCutPoints: [snapshotCut] },
      { omitSnapshotTopCutPointsFallback: true },
    );

    expect(listed).toEqual([]);
  });

  it("trims and dedupes collapsed path ids cited once on a ranked row", () => {
    const rowCut = { ...cut("cut-one"), collapsedPathIds: ["  path-a  ", "path-a", ""] };
    const listed = remediationFactoryCutsForRankedPage({
      items: [item([rowCut])],
      topCutPoints: [],
    });

    expect(listed[0]?.collapsedPathIds).toEqual(["path-a"]);
  });

  it("merges cut points that share the same trimmed cut point id", () => {
    const padded = { ...cut(" cut-shared "), leverageScore: 1, explanationSummary: "stale" };
    const plain = { ...cut("cut-shared"), leverageScore: 9, explanationSummary: "current" };
    const listed = remediationFactoryCutsForRankedPage({
      items: [item([padded]), item([plain])],
      topCutPoints: [],
    });

    expect(listed).toHaveLength(1);
    expect(listed[0]?.leverageScore).toBe(9);
    expect(listed[0]?.explanationSummary).toBe("current");
    expect(listed[0]?.cutPointId).toBe("cut-shared");
  });

  it("trims cut point ids on first-seen ranked-page cuts", () => {
    const padded = cut(" cut-one ");
    const listed = remediationFactoryCutsForRankedPage({
      items: [item([padded])],
      topCutPoints: [],
    });

    expect(listed[0]?.cutPointId).toBe("cut-one");
  });

  it("normalizes collapsed path ids on snapshot top cut points fallback", () => {
    const snapshotCut = { ...cut("cut-snapshot"), collapsedPathIds: ["  path-a  ", "path-a", ""] };
    const listed = remediationFactoryCutsForRankedPage({
      items: [],
      topCutPoints: [snapshotCut],
    });

    expect(listed[0]?.collapsedPathIds).toEqual(["path-a"]);
  });

  it("dedupes snapshot top cuts that share the same trimmed cut point id", () => {
    const low = { ...cut(" cut-a "), leverageScore: 1, explanationSummary: "stale" };
    const high = { ...cut("cut-a"), leverageScore: 9, explanationSummary: "current" };
    const listed = remediationFactoryCutsForRankedPage({
      items: [],
      topCutPoints: [low, high],
    });

    expect(listed).toHaveLength(1);
    expect(listed[0]?.leverageScore).toBe(9);
    expect(listed[0]?.explanationSummary).toBe("current");
    expect(listed[0]?.cutPointId).toBe("cut-a");
  });
});
