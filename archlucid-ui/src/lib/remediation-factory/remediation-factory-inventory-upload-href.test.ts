import { describe, expect, it } from "vitest";

import { REMEDIATION_FACTORY_RANKED_PATHS_EMPTY } from "@/app/(operator)/governance/remediation-factory/remediation-factory-empty-states";
import { EXTRACT_UPLOAD_SETTINGS_CANONICAL_PATH } from "@/lib/extract-upload-settings-evidence-copy";
import { GOVERNANCE_INFRASTRUCTURE_EXTRACT_UPLOAD_PATH } from "@/lib/governance/governance-infrastructure-route-paths";
import { isPathAllowedForProductLine } from "@/lib/product-line/product-line-path-access";
import { remediationFactoryRankedPathsEmptyForProductLine } from "@/lib/remediation-factory/remediation-factory-inventory-upload-href";

function uploadHref(state: { readonly actions?: ReadonlyArray<{ readonly label: string; readonly href: string }> }): string {
  return state.actions?.find((action) => action.label === "Upload inventory")?.href ?? "";
}

describe("remediationFactoryRankedPathsEmptyForProductLine", () => {
  it("sends architecture ranked-path upload to administration extract-upload", () => {
    const state = remediationFactoryRankedPathsEmptyForProductLine("architecture", REMEDIATION_FACTORY_RANKED_PATHS_EMPTY);
    const href = uploadHref(state);

    expect(href).toBe(EXTRACT_UPLOAD_SETTINGS_CANONICAL_PATH);
    expect(isPathAllowedForProductLine(href, "architecture")).toBe(true);
  });

  it("leaves security ranked-path upload on the governance extract-upload page", () => {
    const state = remediationFactoryRankedPathsEmptyForProductLine("security", REMEDIATION_FACTORY_RANKED_PATHS_EMPTY);

    expect(uploadHref(state)).toBe(GOVERNANCE_INFRASTRUCTURE_EXTRACT_UPLOAD_PATH);
    expect(isPathAllowedForProductLine(uploadHref(state), "security")).toBe(true);
  });
});
