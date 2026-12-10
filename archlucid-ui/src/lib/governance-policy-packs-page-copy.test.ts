import { describe, expect, it } from "vitest";

import {
  GOVERNANCE_POLICY_PACKS_LOAD_ERROR_RETRY_LABEL,
  GOVERNANCE_POLICY_PACKS_PAGE_LEAD,
  GOVERNANCE_POLICY_PACKS_PRIMARY_CONTENT_ID,
  GOVERNANCE_POLICY_PACKS_SKIP_LINK_LABEL,
  SECURENOW_GOVERNANCE_POLICY_PACKS_PAGE_LEAD,
  resolveGovernancePolicyPacksPageLead,
} from "@/lib/governance-policy-packs-page-copy";

describe("governance-policy-packs-page-copy", () => {
  it("uses SecureNow page lead without architecture review language", () => {
    expect(resolveGovernancePolicyPacksPageLead("security")).toBe(SECURENOW_GOVERNANCE_POLICY_PACKS_PAGE_LEAD);
    expect(SECURENOW_GOVERNANCE_POLICY_PACKS_PAGE_LEAD).toContain("cloud evidence scans");
    expect(SECURENOW_GOVERNANCE_POLICY_PACKS_PAGE_LEAD).not.toContain("architecture reviews");
  });

  it("keeps architecture page lead unchanged", () => {
    expect(resolveGovernancePolicyPacksPageLead("architecture")).toBe(GOVERNANCE_POLICY_PACKS_PAGE_LEAD);
    expect(resolveGovernancePolicyPacksPageLead()).toBe(GOVERNANCE_POLICY_PACKS_PAGE_LEAD);
    expect(GOVERNANCE_POLICY_PACKS_PAGE_LEAD.toLowerCase()).toContain("review");
    expect(GOVERNANCE_POLICY_PACKS_PAGE_LEAD).not.toBe(SECURENOW_GOVERNANCE_POLICY_PACKS_PAGE_LEAD);
  });

  it("exposes skip-link and primary content ids for policy packs chrome", () => {
    expect(GOVERNANCE_POLICY_PACKS_SKIP_LINK_LABEL).toBe("Skip to policy packs");
    expect(GOVERNANCE_POLICY_PACKS_PRIMARY_CONTENT_ID).toBe("governance-policy-packs-primary-content");
    expect(GOVERNANCE_POLICY_PACKS_LOAD_ERROR_RETRY_LABEL).toBe("Try again");
  });
});
