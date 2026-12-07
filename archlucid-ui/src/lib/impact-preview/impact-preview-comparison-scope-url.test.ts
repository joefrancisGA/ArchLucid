import { describe, expect, it } from "vitest";

import { DEFAULT_IMPACT_PREVIEW_COMPARISON_SCOPE } from "@/lib/impact-preview-page-types";
import {
  impactPreviewComparisonScopeToggleHrefFromSearch,
  parseImpactPreviewComparisonScopeFromSearch,
} from "./impact-preview-comparison-scope-url";

describe("Impact Preview comparison scope URLs", () => {
  it("keeps every scope off when the last enabled filter is toggled off", () => {
    const href = impactPreviewComparisonScopeToggleHrefFromSearch(
      "scope=findings&baseline=review-42",
      "findings",
      { findings: true, risk: false, cost: false, governance: false, evidence: false },
    );
    const url = new URL(href, "https://example.test");

    expect(url.searchParams.get("baseline")).toBe("review-42");
    expect(parseImpactPreviewComparisonScopeFromSearch(url.searchParams.get("scope"))).toEqual({
      findings: false, risk: false, cost: false, governance: false, evidence: false,
    });
  });

  it("preserves the all-on default for missing and blank scope parameters", () => {
    expect(parseImpactPreviewComparisonScopeFromSearch(null)).toEqual(DEFAULT_IMPACT_PREVIEW_COMPARISON_SCOPE);
    expect(parseImpactPreviewComparisonScopeFromSearch(" ")).toEqual(DEFAULT_IMPACT_PREVIEW_COMPARISON_SCOPE);
  });
});
