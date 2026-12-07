import { render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";

import { IntakeTextField } from "@/components/intake/IntakeTextField";

describe("IntakeTextField (ASPECTS-FE-D-46351)", () => {
  it("describes the input with the visible hint paragraph", () => {
    render(
      <IntakeTextField
        id="architecture-name"
        label="Architecture name"
        hint="Use the name sponsors already recognize."
        required
        value=""
        placeholder="Payments platform"
        onChange={() => undefined}
      />,
    );

    const input = screen.getByRole("textbox", { name: /architecture name/i });
    expect(input).toHaveAttribute("aria-describedby", "architecture-name-hint");
    expect(document.getElementById("architecture-name-hint")).toHaveTextContent("sponsors already recognize");
  });
});