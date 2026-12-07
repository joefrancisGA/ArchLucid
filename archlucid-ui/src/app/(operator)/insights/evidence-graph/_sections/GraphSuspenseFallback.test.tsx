import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { GraphSuspenseFallback } from "./GraphSuspenseFallback";

vi.mock("@/lib/demo-ui-env", () => ({
  isBuyerPolishedOperatorShellEnv: () => false,
}));

describe("GraphSuspenseFallback", () => {
  it("uses dashboard container variant and default loading copy", () => {
    render(<GraphSuspenseFallback />);

    expect(screen.getByText("Loading graph")).toBeInTheDocument();
    expect(screen.getByText(/Reading review id from the URL/)).toBeInTheDocument();
  });
});