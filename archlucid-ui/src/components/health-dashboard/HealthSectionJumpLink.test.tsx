import { fireEvent, render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";

import { HealthSectionJumpLink } from "@/components/health-dashboard/HealthSectionJumpLink";

describe("HealthSectionJumpLink (ASPECTS-FE-D-45879)", () => {
  it("announces when the jump target id is missing from the page", () => {
    render(<HealthSectionJumpLink targetId="missing-section" testId="health-jump-link">Jump</HealthSectionJumpLink>);

    fireEvent.click(screen.getByTestId("health-jump-link"));

    expect(screen.getByTestId("health-section-jump-missing-target")).toHaveTextContent(
      'Section "missing-section" is not available on this page yet.',
    );
  });
});