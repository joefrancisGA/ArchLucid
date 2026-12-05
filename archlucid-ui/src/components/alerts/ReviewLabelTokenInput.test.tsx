import { fireEvent, render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { ReviewLabelTokenInput } from "./ReviewLabelTokenInput";

describe("ReviewLabelTokenInput", () => {
  it("adds labels on Enter and ignores case-insensitive duplicates", () => {
    const onChange = vi.fn();

    render(<ReviewLabelTokenInput labels={["Production"]} onChange={onChange} />);

    const input = screen.getByTestId("alert-routing-review-labels-input");
    fireEvent.change(input, { target: { value: "production" } });
    fireEvent.keyDown(input, { key: "Enter" });

    expect(onChange).not.toHaveBeenCalled();

    fireEvent.change(input, { target: { value: "PHI" } });
    fireEvent.keyDown(input, { key: "Enter" });

    expect(onChange).toHaveBeenCalledWith(["Production", "PHI"]);
  });

  it("removes the last label on Backspace when the architecture draft is empty", () => {
    const onChange = vi.fn();

    render(<ReviewLabelTokenInput labels={["Production", "PHI"]} onChange={onChange} />);

    const input = screen.getByTestId("alert-routing-review-labels-input");
    fireEvent.keyDown(input, { key: "Backspace" });

    expect(onChange).toHaveBeenCalledWith(["Production"]);
  });

  it.each(["Enter", ","])("does not commit the draft on composing %s", (key) => {
    const onChange = vi.fn();
    render(<ReviewLabelTokenInput labels={["Production"]} onChange={onChange} />);

    const input = screen.getByTestId("alert-routing-review-labels-input");
    fireEvent.change(input, { target: { value: "確認" } });
    expect(fireEvent.keyDown(input, { key, isComposing: true })).toBe(true);
    expect(onChange).not.toHaveBeenCalled();
    expect(input).toHaveValue("確認");

    fireEvent.keyDown(input, { key: "Enter" });
    expect(onChange).toHaveBeenCalledOnce();
    expect(onChange).toHaveBeenCalledWith(["Production", "確認"]);
  });

  it("keeps committed labels when composing Backspace", () => {
    const onChange = vi.fn();
    render(<ReviewLabelTokenInput labels={["Production", "PHI"]} onChange={onChange} />);

    fireEvent.keyDown(screen.getByTestId("alert-routing-review-labels-input"), {
      key: "Backspace",
      isComposing: true,
    });

    expect(onChange).not.toHaveBeenCalled();
  });
});
