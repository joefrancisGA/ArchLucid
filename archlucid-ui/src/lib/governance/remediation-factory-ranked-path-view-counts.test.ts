import { describe, expect, it } from "vitest";

import { isRemediationFactoryRankedPathViewFiltered } from "@/app/(operator)/governance/remediation-factory/remediation-factory-ranked-path-view-counts";

describe("isRemediationFactoryRankedPathViewFiltered", () => {
  it("treats only the catalog path views as filtered", () => {
    expect(isRemediationFactoryRankedPathViewFiltered("public-exposure")).toBe(true);
    expect(isRemediationFactoryRankedPathViewFiltered("privilege")).toBe(true);
    expect(isRemediationFactoryRankedPathViewFiltered("insufficient-evidence")).toBe(true);
    expect(isRemediationFactoryRankedPathViewFiltered("all")).toBe(false);
    expect(isRemediationFactoryRankedPathViewFiltered("privilege-path")).toBe(false);
  });
});
