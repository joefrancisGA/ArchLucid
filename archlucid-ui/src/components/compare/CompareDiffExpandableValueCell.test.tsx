import { fireEvent, render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";

import { CompareDiffExpandableValueCell } from "@/components/compare/CompareDiffExpandableValueCell";

describe("CompareDiffExpandableValueCell", () => {
  it("exposes aria-expanded and aria-controls on the disclosure control", () => {
    const longValue = "x".repeat(120);

    render(<CompareDiffExpandableValueCell value={longValue} />);

    const toggle = screen.getByRole("button", { name: /show full value/i });

    expect(toggle).toHaveAttribute("aria-expanded", "false");
    expect(toggle.getAttribute("aria-controls")).toBeTruthy();

    fireEvent.click(toggle);

    expect(toggle).toHaveAttribute("aria-expanded", "true");
    expect(screen.getByRole("button", { name: /show less/i })).toBeInTheDocument();
  });
});