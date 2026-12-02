import { act, fireEvent, render, screen, waitFor } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { CopyIdButton } from "./CopyIdButton";

describe("CopyIdButton", () => {
  it("invokes clipboard write with trimmed value", async () => {
    const writeText = vi.fn().mockResolvedValue(undefined);
    vi.stubGlobal("navigator", { clipboard: { writeText } });
    render(<CopyIdButton value="  abc  " aria-label="Copy test id" />);
    fireEvent.click(screen.getByRole("button", { name: "Copy test id" }));
    await waitFor(() => {
      expect(writeText).toHaveBeenCalledWith("abc");
    });
    vi.unstubAllGlobals();
  });

  it("keeps Copied visible for two seconds after the most recent successful copy", async () => {
    vi.useFakeTimers();
    const writeText = vi.fn().mockResolvedValue(undefined);
    vi.stubGlobal("navigator", { clipboard: { writeText } });

    try {
      render(<CopyIdButton value="abc" aria-label="Copy test id" />);
      const button = screen.getByRole("button", { name: "Copy test id" });

      await act(async () => {
        fireEvent.click(button);
      });
      expect(button).toHaveAttribute("title", "Copied");

      act(() => {
        vi.advanceTimersByTime(1_500);
      });
      await act(async () => {
        fireEvent.click(button);
      });
      expect(writeText).toHaveBeenCalledTimes(2);

      act(() => {
        vi.advanceTimersByTime(500);
      });
      expect(button).toHaveAttribute("title", "Copied");

      act(() => {
        vi.advanceTimersByTime(1_500);
      });
      expect(button).toHaveAttribute("title", "Copy");
    } finally {
      vi.useRealTimers();
      vi.unstubAllGlobals();
    }
  });
});
