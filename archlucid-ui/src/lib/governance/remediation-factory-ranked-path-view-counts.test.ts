import { describe, expect, it } from "vitest";

import {
  isRemediationFactoryRankedPathViewFiltered,
  normalizeRemediationFactoryPathViewQuery,
  remediationFactoryPathViewQueryIsCanonical,
  remediationFactoryRankedFindingMatchesSelectedFindingId,
  shouldSkipRemediationFactoryPathViewNavigation,
  remediationFactoryRankedPathMatchesSelectedPathId,
} from "@/app/(operator)/governance/remediation-factory/remediation-factory-ranked-path-view-counts";

describe("isRemediationFactoryRankedPathViewFiltered", () => {
  it("treats only the catalog path views as filtered", () => {
    expect(isRemediationFactoryRankedPathViewFiltered("public-exposure")).toBe(true);
    expect(isRemediationFactoryRankedPathViewFiltered("privilege")).toBe(true);
    expect(isRemediationFactoryRankedPathViewFiltered("insufficient-evidence")).toBe(true);
    expect(isRemediationFactoryRankedPathViewFiltered("all")).toBe(false);
    expect(isRemediationFactoryRankedPathViewFiltered("privilege-path")).toBe(false);
    expect(isRemediationFactoryRankedPathViewFiltered(" Public-Exposure ")).toBe(true);
    expect(isRemediationFactoryRankedPathViewFiltered(" PRIVILEGE ")).toBe(true);
    expect(isRemediationFactoryRankedPathViewFiltered("  INSUFFICIENT-EVIDENCE  ")).toBe(true);
  });
});


describe("shouldSkipRemediationFactoryPathViewNavigation", () => {
  it("still navigates when All paths is chosen but the query carries an unrecognized pathView token", () => {
    expect(shouldSkipRemediationFactoryPathViewNavigation("all", "all", "privilege-path")).toBe(false);
    expect(shouldSkipRemediationFactoryPathViewNavigation("all", "all", " Public-Exposure ")).toBe(false);
  });
  it("skips navigation when the effective view and canonical query already match", () => {
    expect(shouldSkipRemediationFactoryPathViewNavigation("all", "all", null)).toBe(true);
    expect(shouldSkipRemediationFactoryPathViewNavigation("public-exposure", "public-exposure", "public-exposure")).toBe(true);
  });
  it("canonicalizes padded catalog tokens still present in the query", () => {
    expect(shouldSkipRemediationFactoryPathViewNavigation("public-exposure", "public-exposure", " Public-Exposure ")).toBe(false);
  });
});
describe("remediationFactoryPathViewQueryIsCanonical", () => {
  it("treats only absent pathView as canonical for All paths", () => {
    expect(remediationFactoryPathViewQueryIsCanonical(null, "all")).toBe(true);
    expect(remediationFactoryPathViewQueryIsCanonical("bogus", "all")).toBe(false);
    expect(remediationFactoryPathViewQueryIsCanonical("all", "all")).toBe(false);
  });
});
describe("normalizeRemediationFactoryPathViewQuery", () => {
  it("trims padded catalog path views from the query string", () => {
    expect(normalizeRemediationFactoryPathViewQuery("  public-exposure  ")).toBe("public-exposure");
    expect(normalizeRemediationFactoryPathViewQuery("  all  ")).toBe("all");
    expect(normalizeRemediationFactoryPathViewQuery(" privilege-path ")).toBe("all");
    expect(normalizeRemediationFactoryPathViewQuery(" Public-Exposure ")).toBe("public-exposure");
    expect(normalizeRemediationFactoryPathViewQuery(" PRIVILEGE ")).toBe("privilege");
    expect(normalizeRemediationFactoryPathViewQuery(" INSUFFICIENT-EVIDENCE ")).toBe("insufficient-evidence");
  });
});

describe("remediationFactoryRankedPathMatchesSelectedPathId", () => {
  it("matches padded stored path ids to the trimmed selection", () => {
    expect(remediationFactoryRankedPathMatchesSelectedPathId("  path-a  ", "path-a")).toBe(true);
    expect(remediationFactoryRankedPathMatchesSelectedPathId("path-a", "  path-a  ")).toBe(true);
    expect(remediationFactoryRankedPathMatchesSelectedPathId("path-b", "path-a")).toBe(false);
  });
});

describe("remediationFactoryRankedPathMatchesSelectedPathId routing", () => {
  it("matches a routed row id when either side includes padding", () => {
    expect(remediationFactoryRankedPathMatchesSelectedPathId("path-a", "  path-a  ")).toBe(true);
  });
});

describe("remediationFactoryRankedFindingMatchesSelectedFindingId", () => {
  it("matches padded stored finding ids to the trimmed selection", () => {
    const findingId = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa";

    expect(remediationFactoryRankedFindingMatchesSelectedFindingId(`  ${findingId}  `, findingId)).toBe(true);
    expect(remediationFactoryRankedFindingMatchesSelectedFindingId(findingId, `  ${findingId}  `)).toBe(true);
  });
});
