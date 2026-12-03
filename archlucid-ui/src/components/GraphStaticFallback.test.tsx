import { render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";

import { GraphStaticFallback } from "@/components/GraphStaticFallback";

describe("GraphStaticFallback", () => {
  it("uses loading copy without inventing node names", () => {
    render(<GraphStaticFallback />);

    expect(screen.getByRole("status", { name: "Evidence graph loading" })).toBeInTheDocument();
    expect(screen.getByText(/interactive graph will appear/i)).toBeInTheDocument();
    expect(screen.queryByText("Finding")).not.toBeInTheDocument();
    expect(screen.queryByText("Decisions")).not.toBeInTheDocument();
  });
});
