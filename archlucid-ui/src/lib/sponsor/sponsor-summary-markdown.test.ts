import { describe, expect, it } from "vitest";

import { buildSponsorSummaryMarkdown, type SponsorRoiSummary } from "./sponsor-summary-markdown";

function minimalSummary(overrides: Partial<SponsorRoiSummary> = {}): SponsorRoiSummary {
  return {
    totalEstimatedUsdSavings: 0,
    systemCount: 0,
    latestRunCount: 0,
    eaDiscountMultiplier: 1,
    savingsPricingBasis: "test",
    systems: [],
    topSystemicIssues: [],
    ...overrides,
  };
}

describe("buildSponsorSummaryMarkdown realized value honesty", () => {
  it("states when realized value was not stored", () => {
    const markdown = buildSponsorSummaryMarkdown(minimalSummary());

    expect(markdown).toContain("Realized value was not stored.");
  });

  it("does not sum missing disposition amounts as zero in the sponsor export", () => {
    const markdown = buildSponsorSummaryMarkdown(minimalSummary({
      basisBreakdown: {
        openEstimatedUsd: 50,
        needsEvidenceUsd: null as unknown as number,
        acceptedRiskUsd: 0,
        deferredUsd: 8,
        waivedUsd: null as unknown as number,
        realizedUsd: -5,
        rejectedNotApplicableUsd: 0,
        totalPotentialUsd: 50,
      },
    }));

    expect(markdown).toContain("**Identified savings (open or awaiting evidence):** Savings amount was not stored.");
    expect(markdown).toContain("**Findings marked remediated:** -$5");
    expect(markdown).toContain("**Excluded from realized (deferred / waived / accepted-risk / not applicable):** Savings amount was not stored.");
  });

  it("states when median time to remediation was not stored", () => {
    const markdown = buildSponsorSummaryMarkdown(
      minimalSummary({
        realizedValue: {
          findingsRemediatedCount30Days: 0,
          activeWaiversCount: 0,
          waiversRetiredCount30Days: 0,
          waiverExpiryReversionCount30Days: 0,
          medianTimeToRemediationDays: null,
        },
      }),
    );

    expect(markdown).toContain("Median time to remediation was not stored.");
  });

  it("states when portfolio counts were not stored (P-09, P-11–P-13)", () => {
    const markdown = buildSponsorSummaryMarkdown(
      minimalSummary({
        systemCount: Number.NaN,
        latestRunCount: undefined as unknown as number,
        savingsPricingBasis: "",
        eaDiscountMultiplier: Number.NaN,
      }),
    );

    expect(markdown).toContain("Systems reviewed count was not stored.");
    expect(markdown).toContain("Latest run count was not stored.");
    expect(markdown).toContain("Savings pricing basis was not stored.");
    expect(markdown).toContain("EA discount multiplier was not stored.");
    expect(markdown).toContain("Orphan candidate count was not stored.");
  });

  it("labels None severity and missing system names in export tables (P-04, P-09)", () => {
    const markdown = buildSponsorSummaryMarkdown(
      minimalSummary({
        topSystemicIssues: [{ category: "Cost", severity: "None", count: 2 }],
        systems: [{ systemName: "", runId: "run-a", committedUtc: null, estimatedUsdSavings: null }],
      }),
    );

    expect(markdown).toContain("No severity band was stored.");
    expect(markdown).toContain("System name was stored empty.");
  });

  it("prints zero median when stored as zero", () => {
    const markdown = buildSponsorSummaryMarkdown(
      minimalSummary({
        realizedValue: {
          findingsRemediatedCount30Days: 1,
          activeWaiversCount: 0,
          waiversRetiredCount30Days: 0,
          waiverExpiryReversionCount30Days: 0,
          medianTimeToRemediationDays: 0,
        },
      }),
    );

    expect(markdown).toContain("**Median time to remediation (days):** 0");
  });
  it("labels category, committed time, and attested realized fields honestly", () => {
    const markdown = buildSponsorSummaryMarkdown(minimalSummary({
      topSystemicIssues: [{ category: "", severity: "High", count: 1 }],
      systems: [{ systemName: "Payments", runId: "", committedUtc: "", estimatedUsdSavings: null }],
      realizedValue: {
        findingsRemediatedCount30Days: 0,
        activeWaiversCount: 0,
        waiversRetiredCount30Days: 0,
        waiverExpiryReversionCount30Days: 0,
        attestedIncidentsAvoided: null,
        attestedRevenueOrRetentionImpact: "",
        attestedReviewerTimeSavedNote: null,
      },
    }));

    expect(markdown).toContain("Category was stored empty.");
    expect(markdown).toContain("Committed time was stored empty.");
    expect(markdown).toContain("Attested revenue or retention impact was stored empty.");
  });

});
