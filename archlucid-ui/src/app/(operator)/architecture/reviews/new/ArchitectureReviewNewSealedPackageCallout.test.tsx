import { render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";

import { ArchitectureReviewNewSealedPackageCallout } from "./ArchitectureReviewNewSealedPackageCallout";

describe("ArchitectureReviewNewSealedPackageCallout", () => {
  it("states that starting a review is not a sealed package", () => {
    render(<ArchitectureReviewNewSealedPackageCallout />);

    expect(screen.getByTestId("architecture-review-new-sealed-package-callout")).toHaveTextContent(/sealed evaluation package/i);
  });

  it("explains how to export in the app without exposing an early action or a shell command", () => {
    render(<ArchitectureReviewNewSealedPackageCallout />);

    const callout = screen.getByRole("status");
    expect(callout).toHaveTextContent(/after finalizing.+Sponsor packet.+export and share/i);
    expect(callout).not.toHaveTextContent(/PowerShell|\.ps1|collect-first-pilot-proof/i);
    expect(screen.queryByRole("link", { name: /Sponsor packet/i })).not.toBeInTheDocument();
  });
});
