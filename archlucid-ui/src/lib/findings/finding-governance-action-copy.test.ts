import { describe, expect, it } from "vitest";

import {
  GOVERNANCE_ACTION_REGION_LEAD,
  GOVERNANCE_ACTION_REGION_TITLE,
  dispositionTransitionCopy,
  validateRemediationOwnerInput,
} from "@/lib/findings/finding-governance-action-copy";

describe("finding-governance-action-copy", () => {
  it("exposes governance region title", () => {
    expect(GOVERNANCE_ACTION_REGION_TITLE).toBe("Act on this finding");
  });

  it("accepts email remediation owners", () => {
    expect(validateRemediationOwnerInput("owner@example.com")).toBeNull();
  });

  it("rejects obviously invalid owners", () => {
    expect(validateRemediationOwnerInput("x")).toMatch(/valid/i);
  });

  it("treats blank remediation owner as optional", () => {
    expect(validateRemediationOwnerInput("")).toBeNull();
    expect(validateRemediationOwnerInput("   ")).toBeNull();
  });

  it("accepts guid-like remediation owners", () => {
    expect(validateRemediationOwnerInput("11111111-1111-1111-1111-111111111111")).toBeNull();
  });

  it("documents disposition transitions without mutating finalized records", () => {
    expect(GOVERNANCE_ACTION_REGION_LEAD).toContain("disposition");
    expect(dispositionTransitionCopy("Deferred")).toContain("Finalized review record");
    expect(dispositionTransitionCopy("RejectedAsNotApplicable")).toContain("does not apply");
  });
});
