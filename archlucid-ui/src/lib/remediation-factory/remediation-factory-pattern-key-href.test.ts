import { describe, expect, it } from "vitest";

import { GOVERNANCE_REMEDIATION_PATTERNS_PATH, SECURENOW_REMEDIATION_PATTERNS_PATH } from "@/lib/governance/governance-route-paths";
import { isPathAllowedForProductLine } from "@/lib/product-line/product-line-path-access";
import { remediationFactoryPatternKeyHref } from "@/lib/remediation-factory/remediation-factory-pattern-key-href";

describe("remediationFactoryPatternKeyHref", () => {
  it("opens the architecture remediation pattern registry", () => {
    const href = remediationFactoryPatternKeyHref("architecture", "storage.encrypt");

    expect(href).toBe(GOVERNANCE_REMEDIATION_PATTERNS_PATH);
    expect(isPathAllowedForProductLine(href, "architecture")).toBe(true);
  });

  it("opens the security remediation pattern registry", () => {
    const href = remediationFactoryPatternKeyHref("security", "storage.encrypt");

    expect(href).toBe(SECURENOW_REMEDIATION_PATTERNS_PATH);
    expect(isPathAllowedForProductLine(href, "security")).toBe(true);
  });
});
