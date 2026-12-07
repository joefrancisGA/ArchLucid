import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { CtoDemoSponsorLandingRedirect } from "@/components/cto-demo/CtoDemoSponsorLandingRedirect";

vi.mock("@/lib/cto-demo-presenter-pack", () => ({
  isCtoDemoSponsorLandingEnv: () => true,
}));

vi.mock("@/lib/buyer/buyer-cto-demo-tour", () => ({
  getStartCtoDemoTourHref: () => "/insights/sponsor-report",
  readBuyerCtoDemoTourActive: () => true,
}));

describe("CtoDemoSponsorLandingRedirect", () => {
  it("shows redirect status while navigation is in flight", () => {
    const replaceLocation = vi.fn();
    Object.defineProperty(window, "location", {
      configurable: true,
      value: { replace: replaceLocation },
    });

    render(<CtoDemoSponsorLandingRedirect />);

    expect(screen.getByRole("status")).toHaveTextContent(/redirecting to demo/i);
    expect(replaceLocation).toHaveBeenCalledWith("/insights/sponsor-report");
  });
});