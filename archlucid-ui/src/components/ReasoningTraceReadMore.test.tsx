import { fireEvent, render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";
import { ReasoningTraceReadMore } from "./ReasoningTraceReadMore";

describe("ReasoningTraceReadMore", () => {
  it("keeps the preview on a grapheme boundary and expands to the original trace", () => {
    const prefix = "x".repeat(499);
    const trace = prefix + "e\u0301" + " with more context";
    const { container } = render(<ReasoningTraceReadMore heading="Reasoning" trace={trace} />);

    expect(container.querySelector("p")?.textContent).toBe(prefix + "…");
    fireEvent.click(screen.getByRole("button", { name: "Expand full reasoning" }));
    expect(container.querySelector("p")?.textContent).toBe(trace);
  });
});
