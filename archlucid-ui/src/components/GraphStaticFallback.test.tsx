import { render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";

import { GraphStaticFallback } from "@/components/GraphStaticFallback";

describe("GraphStaticFallback", () => {
  it("uses loading copy without inventing node names", () => {
    render(<GraphStaticFallback />);

    expect(
      screen.getByRole("status", {
        name: "Loading the architecture graph. These boxes are not nodes stored on this review.",
      }),
    ).toBeInTheDocument();
    expect(screen.getByText(/boxes are not nodes stored on this review/i)).toBeInTheDocument();
    expect(screen.queryByText("Finding")).not.toBeInTheDocument();
    expect(screen.queryByText("Decisions")).not.toBeInTheDocument();
  });
});
