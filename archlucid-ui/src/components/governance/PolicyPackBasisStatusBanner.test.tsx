import { render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";

import { PolicyPackBasisStatusBanner } from "@/components/governance/PolicyPackBasisStatusBanner";
import { auditTrailNavHref } from "@/lib/audit-nav-paths";
import { getShowcaseManifestHref } from "@/lib/buyer/buyer-safe-review-navigation";
import { SHOWCASE_STATIC_DEMO_RUN_ID } from "@/lib/showcase-static-demo";

describe("PolicyPackBasisStatusBanner", () => {
  it("renders policy-pack basis copy and calm action links without arrow glyphs", () => {
    render(<PolicyPackBasisStatusBanner />);

    expect(screen.getByTestId("policy-pack-basis-status-banner")).toBeInTheDocument();
    expect(screen.getByText("Policy pack basis")).toBeInTheDocument();
    expect(screen.getByText(/Policy guardrails referenced by this review/)).toBeInTheDocument();
    expect(screen.getByRole("link", { name: "View finalized review record" })).toBeInTheDocument();
    expect(screen.getByRole("link", { name: "View evidence trail" })).toBeInTheDocument();
    expect(screen.getByRole("link", { name: "View audit trail" })).toBeInTheDocument();
    expect(screen.queryByText(/→/)).not.toBeInTheDocument();
    expect(screen.getByRole("link", { name: "View audit trail" })).toHaveAttribute(
      "href",
      auditTrailNavHref(SHOWCASE_STATIC_DEMO_RUN_ID),
    );
    expect(screen.getByRole("link", { name: "View finalized review record" })).toHaveAttribute(
      "href",
      getShowcaseManifestHref(),
    );

    // Assert accessibility semantics via role-based query
    expect(screen.getByRole("status")).toBeInTheDocument();
  });
});
