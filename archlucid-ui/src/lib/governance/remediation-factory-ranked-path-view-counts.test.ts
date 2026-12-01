import { describe, expect, it } from "vitest";

import {
  isRemediationFactoryRankedPathViewFiltered,
  remediationFactoryRankedPathMatchesSelectedPathId,
} from "@/app/(operator)/governance/remediation-factory/remediation-factory-ranked-path-view-counts";

describe("isRemediationFactoryRankedPathViewFiltered", () => {
  it("treats only the catalog path views as filtered", () => {
    expect(isRemediationFactoryRankedPathViewFiltered("public-exposure")).toBe(true);
    expect(isRemediationFactoryRankedPathViewFiltered("privilege")).toBe(true);
    expect(isRemediationFactoryRankedPathViewFiltered("insufficient-evidence")).toBe(true);
    expect(isRemediationFactoryRankedPathViewFiltered("all")).toBe(false);
    expect(isRemediationFactoryRankedPathViewFiltered("privilege-path")).toBe(false);
  });
});

describe("remediationFactoryRankedPathMatchesSelectedPathId", () => {
  it("matches padded stored path ids to the trimmed selection", () => {
    expect(remediationFactoryRankedPathMatchesSelectedPathId("  path-a  ", "path-a")).toBe(true);
    expect(remediationFactoryRankedPathMatchesSelectedPathId("path-a", "  path-a  ")).toBe(true);
    expect(remediationFactoryRankedPathMatchesSelectedPathId("path-b", "path-a")).toBe(false);
  });
});
