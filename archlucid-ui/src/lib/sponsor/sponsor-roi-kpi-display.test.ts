import { describe, expect, it } from "vitest";

import { presentCostEvidenceFreshness, presentSponsorKpiCount } from "@/lib/sponsor/sponsor-roi-kpi-display";

describe("presentSponsorKpiCount", () => {
  it("returns unavailable when governance load failed", () => {
    const result = presentSponsorKpiCount(undefined, { loading: false, unavailable: true });

    expect(result.display).toBe("Unavailable");
    expect(result.footnote).toMatch(/could not be loaded/i);
  });

  it("returns Not returned for missing values", () => {
    const result = presentSponsorKpiCount(undefined, { loading: false });

    expect(result.display).toBe("Not returned");
    expect(result.state).toBe("missing");
  });

  it("distinguishes zero from missing", () => {
    const result = presentSponsorKpiCount(0, { loading: false });

    expect(result.display).toBe("0");
    expect(result.state).toBe("zero");
    expect(result.footnote).toContain("Zero is a measured count");
  });

  it("can suppress repeated zero footnotes on sponsor surfaces", () => {
    const result = presentSponsorKpiCount(0, { loading: false, suppressZeroFootnote: true });

    expect(result.footnote).toBeNull();
  });

  it("formats finite counts", () => {
    const result = presentSponsorKpiCount(1284, { loading: false });

    expect(result.display).toBe("1,284");
    expect(result.state).toBe("value");
  });
});

describe("presentCostEvidenceFreshness", () => {
  it("marks demo-derived pricing basis", () => {
    const result = presentCostEvidenceFreshness({
      loading: false,
      status: "Fresh",
      savingsPricingBasis: "Illustrative demo pricing",
      staleAfterDays: 30,
    });

    expect(result.state).toBe("demo-derived");
    expect(result.display).toBe("Illustrative");
  });

  it("links stale evidence to inventory upload runbook with cloud-neutral footnote", () => {
    const result = presentCostEvidenceFreshness({
      loading: false,
      status: "Stale",
      savingsPricingBasis: "Measured",
      staleAfterDays: 14,
    });

    expect(result.state).toBe("stale");
    expect(result.runbookHref).toContain("AZURE_EXTRACTOR_UPLOAD");
    expect(result.footnote?.toLowerCase()).not.toContain("azure extractor");
    expect(result.footnote?.toLowerCase()).toContain("inventory");
  });

  it("returns unavailable when status missing", () => {
    const result = presentCostEvidenceFreshness({
      loading: false,
      status: undefined,
      savingsPricingBasis: undefined,
      staleAfterDays: undefined,
    });

    expect(result.state).toBe("missing");
    expect(["Unavailable", "Cost baseline not configured"]).toContain(result.display);
  });

  it("uses sponsor-friendly labels when requested", () => {
    const result = presentCostEvidenceFreshness({
      loading: false,
      status: "Missing",
      savingsPricingBasis: "Measured",
      staleAfterDays: 30,
      executiveSurface: true,
    });

    expect(result.display).toBe("Cost baseline not configured");
  });
});
