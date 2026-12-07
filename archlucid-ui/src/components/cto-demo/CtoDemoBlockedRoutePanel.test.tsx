import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { CtoDemoBlockedRoutePanel } from "@/components/cto-demo/CtoDemoBlockedRoutePanel";

vi.mock("@/lib/buyer/buyer-cto-demo-tour", () => ({
  readBuyerCtoDemoTourActive: () => false,
  resolveBuyerCtoDemoTourNavigation: () => ({ stepIndex: null, next: null }),
}));

vi.mock("@/components/product-line/ProductLineProvider", () => ({
  useProductLine: () => ({ productLine: "security" }),
}));

describe("CtoDemoBlockedRoutePanel", () => {
  it("uses product-line display name for eyebrow and document title", () => {
    render(
      <CtoDemoBlockedRoutePanel
        entry={{ prefix: "/billing", label: "Billing", description: "Subscription management." }}
      />,
    );

    expect(screen.getByText("SecureNow")).toBeInTheDocument();
    expect(document.title).toBe("Billing — SecureNow");
  });
});