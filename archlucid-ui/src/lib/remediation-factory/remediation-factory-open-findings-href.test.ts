import { describe, expect, it } from "vitest";

import { remediationFactoryOpenFindingsHref } from "./remediation-factory-open-findings-href";

describe("remediationFactoryOpenFindingsHref", () => {
  it("opens the findings queue instead of the assigned-to-me queue", () => {
    expect(remediationFactoryOpenFindingsHref("security")).toBe("/compliance/findings?filter=open");
    expect(remediationFactoryOpenFindingsHref("architecture")).toBe("/governance/findings?filter=open");
    expect(remediationFactoryOpenFindingsHref("security")).not.toContain("assigned-to-me");
    expect(remediationFactoryOpenFindingsHref("architecture")).not.toContain("assigned-to-me");
  });
});
