import { fireEvent, render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { InteractiveChip } from "./interactive-chip";

describe("InteractiveChip", () => {
  it("exposes a disabled destination without a live href or click callback", () => {
    const activate = vi.fn();
    const { rerender } = render(
      <InteractiveChip href="/workbench" disabled onClick={activate}>Unavailable filter</InteractiveChip>,
    );
    const link = screen.getByRole("link", { name: "Unavailable filter" });
    expect(link).toHaveAttribute("aria-disabled", "true");
    expect(link).toHaveAttribute("tabindex", "-1");
    expect(link).not.toHaveAttribute("href");
    fireEvent.click(link, { ctrlKey: true });
    expect(activate).not.toHaveBeenCalled();

    rerender(<InteractiveChip href="/workbench" onClick={(event) => { event.preventDefault(); activate(); }}>Available filter</InteractiveChip>);
    const enabled = screen.getByRole("link", { name: "Available filter" });
    expect(enabled).toHaveAttribute("href", "/workbench");
    fireEvent.click(enabled);
    expect(activate).toHaveBeenCalledOnce();
  });

  it("keeps an aria-disabled action inactive even when it remains focusable", () => {
    const activate = vi.fn();
    render(<InteractiveChip aria-disabled onClick={activate}>Calculate</InteractiveChip>);
    const button = screen.getByRole("button", { name: "Calculate" });
    expect(button).toHaveAttribute("aria-disabled", "true");
    expect(button).not.toBeDisabled();
    fireEvent.click(button);
    expect(activate).not.toHaveBeenCalled();
  });
});
