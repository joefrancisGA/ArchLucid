import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { formatHelpFollowUpLinkAccessibleName } from "@/lib/help/help-follow-up-link-label";
import { POLICY_PACKS_HUB_FOLLOW_UPS_TITLE } from "@/lib/policy/policy-packs-hub-evidence-copy";
import { resolvePolicyPacksHubOrientationSources } from "@/lib/policy/policy-packs-hub-evidence-copy";
import { PolicyPacksClaimOrientationStrip } from "./PolicyPacksClaimOrientationStrip";

vi.mock("@/components/product-line/ProductLineProvider", () => ({
  useProductLine: () => ({ productLine: "architecture" }),
}));

describe("PolicyPacksClaimOrientationStrip", () => {
  it("renders sources without claim-discipline hero band", () => {
    render(<PolicyPacksClaimOrientationStrip />);

    const expectedSources = resolvePolicyPacksHubOrientationSources("architecture");

    expect(screen.queryByRole("heading", { level: 2, name: /What this/i })).not.toBeInTheDocument();
    expect(screen.getByTestId("policy-packs-hub-sources")).toBeInTheDocument();
    expect(screen.getByRole("heading", { level: 2, name: POLICY_PACKS_HUB_FOLLOW_UPS_TITLE })).toBeInTheDocument();
    const first = expectedSources[0];

    expect(first).toBeDefined();
    expect(screen.getByRole("link", { name: formatHelpFollowUpLinkAccessibleName(first.href, first.label) })).toHaveAttribute(
      "href",
      first.href,
    );
  });
});
