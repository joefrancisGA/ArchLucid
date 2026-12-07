import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

vi.mock("@/components/product-line/ProductLineProvider", () => ({
  useProductLine: vi.fn(),
}));

import { useProductLine } from "@/components/product-line/ProductLineProvider";
import { GOVERNANCE_INFRASTRUCTURE_OVERVIEW_PAGE_TITLE } from "@/lib/governance/governance-infrastructure-copy";
import {
  GOVERNANCE_INFRASTRUCTURE_PATH,
  SECURENOW_INFRASTRUCTURE_PATH,
} from "@/lib/governance/governance-infrastructure-route-paths";

import { ResourcesExplorerBreadcrumb } from "./ResourcesExplorerBreadcrumb";

describe("ResourcesExplorerBreadcrumb", () => {
  it("uses the SecureNow infrastructure overview path for security", () => {
    vi.mocked(useProductLine).mockReturnValue({ productLine: "security" });

    render(<ResourcesExplorerBreadcrumb />);

    expect(screen.getByTestId("infra-resource-explorer-breadcrumb")).toBeInTheDocument();
    expect(screen.getByRole("link", { name: GOVERNANCE_INFRASTRUCTURE_OVERVIEW_PAGE_TITLE })).toHaveAttribute(
      "href",
      SECURENOW_INFRASTRUCTURE_PATH,
    );
  });

  it("uses the governance infrastructure overview path for architecture", () => {
    vi.mocked(useProductLine).mockReturnValue({ productLine: "architecture" });

    render(<ResourcesExplorerBreadcrumb />);

    expect(screen.getByRole("link", { name: GOVERNANCE_INFRASTRUCTURE_OVERVIEW_PAGE_TITLE })).toHaveAttribute(
      "href",
      GOVERNANCE_INFRASTRUCTURE_PATH,
    );
  });
});