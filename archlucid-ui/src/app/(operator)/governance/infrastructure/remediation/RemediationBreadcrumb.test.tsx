import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

vi.mock("@/components/product-line/ProductLineProvider", () => ({
  useProductLine: vi.fn(),
}));

import { useProductLine } from "@/components/product-line/ProductLineProvider";
import { GOVERNANCE_INFRASTRUCTURE_OVERVIEW_PAGE_TITLE } from "@/lib/governance/governance-infrastructure-copy";
import { GOVERNANCE_INFRASTRUCTURE_PATH } from "@/lib/governance/governance-infrastructure-route-paths";
import { SECURENOW_NAV_LABELS } from "@/lib/product-line/securenow-nav-labels";

import { RemediationBreadcrumb } from "./RemediationBreadcrumb";

describe("RemediationBreadcrumb", () => {
  it("renders a SecureNow home trail for the security product line", () => {
    vi.mocked(useProductLine).mockReturnValue({ productLine: "security" });

    render(<RemediationBreadcrumb />);

    expect(screen.getByTestId("infra-remediation-breadcrumb")).toBeInTheDocument();
    expect(screen.getByRole("link", { name: SECURENOW_NAV_LABELS["/"] })).toHaveAttribute("href", "/");
    expect(screen.getByText(SECURENOW_NAV_LABELS["/security/remediation-instances"])).toBeInTheDocument();
  });

  it("renders governance infrastructure overview parent for architecture", () => {
    vi.mocked(useProductLine).mockReturnValue({ productLine: "architecture" });

    render(<RemediationBreadcrumb />);

    const parent = screen.getByRole("link", { name: GOVERNANCE_INFRASTRUCTURE_OVERVIEW_PAGE_TITLE });
    expect(parent).toHaveAttribute("href", GOVERNANCE_INFRASTRUCTURE_PATH);
  });
});