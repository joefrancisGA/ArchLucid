import { describe, expect, it } from "vitest";

import {
  mapAttackerSecurityStatePathAuthority,
  shouldSuppressAuthoritativeExposureClaims,
} from "@/lib/security-evidence-path-authority-display";

describe("security-evidence-path-authority-display", () => {
  it("maps suppress flag from API payload", () => {
    const mapped = mapAttackerSecurityStatePathAuthority({
      authorizesExecution: false,
      suppressAuthoritativeExposureClaims: true,
      pathFeasibilityStatus: "unknown",
      reasonCode: "coverage",
      reportingGate: "withhold",
      searchComplete: false,
    });

    expect(mapped).not.toBeNull();
    expect(shouldSuppressAuthoritativeExposureClaims(mapped)).toBe(true);
    expect(mapped?.authorizesExecution).toBe(false);
  });

  it("treats missing authority as no suppress", () => {
    expect(shouldSuppressAuthoritativeExposureClaims(null)).toBe(false);
    expect(shouldSuppressAuthoritativeExposureClaims(undefined)).toBe(false);
    expect(shouldSuppressAuthoritativeExposureClaims(
      mapAttackerSecurityStatePathAuthority({ suppressAuthoritativeExposureClaims: false }),
    )).toBe(false);
  });
});