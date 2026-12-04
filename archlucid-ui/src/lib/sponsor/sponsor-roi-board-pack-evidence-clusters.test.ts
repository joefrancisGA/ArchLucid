import { describe, expect, it } from "vitest";

import {
  boardPackClusterPostureLabel,
  buildBoardPackEvidenceClusterRows,
} from "@/lib/sponsor/sponsor-roi-board-pack-evidence-clusters";
import type { SponsorRoiSummary } from "@/lib/sponsor/sponsor-report-markdown";

function baseSummary(overrides: Partial<SponsorRoiSummary> = {}): SponsorRoiSummary {
  return {
    totalEstimatedUsdSavings: 1000,
    systemCount: 1,
    latestRunCount: 1,
    eaDiscountMultiplier: 1,
    savingsPricingBasis: "Retail",
    systems: [],
    topSystemicIssues: [],
    ...overrides,
  };
}

describe("buildBoardPackEvidenceClusterRows", () => {
  it("marks cost cluster extractor-backed when evidence is fresh", () => {
    const rows = buildBoardPackEvidenceClusterRows(
      baseSummary({
        costEvidenceFreshnessStatus: "Fresh",
        businessImpactCategoryCounts: { costThemeCount: 3, securityComplianceThemeCount: 0, reliabilityThemeCount: 0 },
        topSystemicIssues: [{ category: "Cost optimization", severity: "Warning", count: 3 }],
      }),
    );

    expect(rows[0]?.posture).toBe("extractor-backed");
    expect(boardPackClusterPostureLabel(rows[0]!.posture)).toBe("Extractor-backed");
  });

  it("uses the reported cost theme count instead of the count in the top-issues slice", () => {
    const rows = buildBoardPackEvidenceClusterRows(
      baseSummary({
        businessImpactCategoryCounts: { costThemeCount: 9, securityComplianceThemeCount: 0, reliabilityThemeCount: 0 },
        topSystemicIssues: [{ category: "Cost optimization", severity: "Warning", count: 2 }],
      }),
    );

    expect(rows).toHaveLength(1);
    expect(rows[0]).toMatchObject({ clusterLabel: "Cost optimization", findingCount: 9 });
  });

  it("marks cost cluster illustrative when basis is demo", () => {
    const rows = buildBoardPackEvidenceClusterRows(
      baseSummary({
        savingsPricingBasis: "Illustrative demo",
        topSystemicIssues: [{ category: "Cost", severity: "Warning", count: 2 }],
      }),
    );

    expect(rows[0]?.posture).toBe("illustrative");
  });

  it("marks non-cost clusters as review-backed", () => {
    const rows = buildBoardPackEvidenceClusterRows(
      baseSummary({
        topSystemicIssues: [
          { category: "Security architecture", severity: "Critical", count: 4 },
          { category: "Cost", severity: "Warning", count: 1 },
        ],
      }),
    );

    expect(rows).toHaveLength(2);
    expect(rows.find((row) => row.clusterLabel === "Security architecture")?.posture).toBe("review-backed");
    expect(rows.find((row) => row.clusterLabel === "Cost optimization")?.posture).toBe("illustrative");
  });
});
