import { describe, expect, it, vi } from "vitest";

vi.mock("@/lib/buyer/buyer-golden-manifest-summary-highlights", () => ({
  applyBuyerPolishedGoldenManifestSummaryHighlights: (highlights: readonly string[]) => [...highlights],
}));

import {
  buildSponsorLensCompareSummary,
  SPONSOR_LENS_INSUFFICIENT_DATA_MESSAGE,
} from "@/lib/build-sponsor-lens-compare-summary";
import type { GoldenManifestComparison } from "@/types/comparison";

const goldenWithFindingDelta: GoldenManifestComparison = {
  baseRunId: "base",
  targetRunId: "target",
  decisionChanges: [{ decisionKey: "region", baseValue: "east", targetValue: "west", changeType: "Modified" }],
  requirementChanges: [],
  securityChanges: [{ controlName: "f-1", baseStatus: "Pass", targetStatus: "Fail" }],
  topologyChanges: [],
  costChanges: [],
  summaryHighlights: [],
};

describe("buildSponsorLensCompareSummary", () => {
  it("returns insufficient-data path when golden is null", () => {
    const summary = buildSponsorLensCompareSummary({
      golden: null,
      executionModeHonesty: null,
      governanceDiff: null,
    });

    expect(summary.insufficientData).toBe(true);
    expect(summary.insufficientMessage).toBe(SPONSOR_LENS_INSUFFICIENT_DATA_MESSAGE);
    expect(summary.bullets).toEqual([]);
  });

  it.each([
    { baselineMode: "Real", updatedMode: "Real", modesDiffer: false, anyNonReal: false, caveat: null },
    { baselineMode: "Simulator", updatedMode: "Real", modesDiffer: true, anyNonReal: true, caveat: "Execution modes differ" },
    { baselineMode: "Simulator", updatedMode: "Simulator", modesDiffer: false, anyNonReal: true, caveat: "At least one review used non-real execution" },
  ] as const)("caps sponsor bullets and preserves any execution-mode caveat ($baselineMode → $updatedMode)", ({
    baselineMode, updatedMode, modesDiffer, anyNonReal, caveat,
  }) => {
    const summary = buildSponsorLensCompareSummary({
      golden: goldenWithFindingDelta,
      executionModeHonesty: {
        baselineMode,
        updatedMode,
        modesDiffer,
        anyNonReal,
        advisoryParagraph: caveat,
        modeUnavailable: false,
      },
      governanceDiff: {
        baselineManifest: {
          ruleSetId: null,
          ruleSetVersion: null,
          complianceRuleKeyCount: null,
          complianceRuleKeys: [],
          atCommit: null,
        },
        targetManifest: {
          ruleSetId: "rs",
          ruleSetVersion: "2",
          complianceRuleKeyCount: 2,
          complianceRuleKeys: ["a", "b"],
          atCommit: null,
        },
        manifestRuleSetChanges: [],
        currentEffective: null,
        usesCurrentEffectiveOnly: true,
        complianceRuleKeyDiff: [],
        materialComplianceRuleKeyChanges: [{ key: "a", changeType: "added" }],
        hasManifestGovernanceDelta: true,
      },
    });

    expect(summary.insufficientData).toBe(false);
    expect(summary.bullets).toHaveLength(3);
    expect(summary.bullets.some((bullet) => bullet.includes("finding or posture shift"))).toBe(true);
    expect(summary.bullets.some((bullet) => bullet.includes("architecture decision"))).toBe(true);
    expect(summary.bullets[0]).toContain(caveat ?? "finding or posture shift");
    if (caveat === null) {
      expect(summary.bullets[2]).toContain("compliance rule");
    }
  });
});
