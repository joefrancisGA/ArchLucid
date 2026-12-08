import { render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";

import { FindingsSortSelect } from "@/components/findings/FindingsSortSelect";

describe("FindingsSortSelect (ASPECTS-FE-D-45784)", () => {
  it("renders a UTF-8 title ascending label without mojibake", () => {
    render(<FindingsSortSelect id="findings-sort" sort="trust-then-severity" onSortChange={() => undefined} />);

    const option = screen.getByRole("option", { name: "Title (A–Z)" });

    expect(option).toHaveAttribute("value", "title-asc");
  });
});