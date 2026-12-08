import { render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";

import { GraphStaticFallback } from "@/components/GraphStaticFallback";

describe("GraphStaticFallback", () => {
  it("uses Evidence graph copy without inventing node names", () => {
    render(<GraphStaticFallback />);

    expect(
      screen.getByRole("status", {
        name: "Evidence graph: context, primary finding, decisions, and finalized signed package",
      }),
    ).toBeInTheDocument();
    expect(
      screen.getByText(/Evidence graph — the interactive graph appears once the viewer has loaded\./i),
    ).toBeInTheDocument();
    expect(screen.queryByText("Finding")).not.toBeInTheDocument();
    expect(screen.queryByText("Decisions")).not.toBeInTheDocument();
  });
});
