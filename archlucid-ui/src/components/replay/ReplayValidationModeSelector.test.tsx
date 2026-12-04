import { act, fireEvent, render, screen } from "@testing-library/react";
import { useState } from "react";
import { describe, expect, it, vi } from "vitest";

import { ReplayValidationModeSelector } from "./ReplayValidationModeSelector";

describe("ReplayValidationModeSelector", () => {
  it("moves selection and focus with arrows, wraps, and keeps one tab stop", () => {
    function ControlledSelector() {
      const [mode, setMode] = useState("RebuildManifest");

      return <ReplayValidationModeSelector mode={mode} onModeChange={setMode} />;
    }

    render(<ControlledSelector />);

    const [stored, rebuild, full] = screen.getAllByRole("radio");
    act(() => rebuild.focus());

    fireEvent.keyDown(rebuild, { key: "ArrowDown" });
    expect(full).toHaveFocus();
    expect(full).toHaveAttribute("aria-checked", "true");
    expect(full.tabIndex).toBe(0);
    expect(rebuild.tabIndex).toBe(-1);
    expect(stored.tabIndex).toBe(-1);

    fireEvent.keyDown(full, { key: "ArrowRight" });
    expect(stored).toHaveFocus();
    expect(stored).toHaveAttribute("aria-checked", "true");

    fireEvent.keyDown(stored, { key: "ArrowLeft" });
    expect(full).toHaveFocus();
    expect(full).toHaveAttribute("aria-checked", "true");

    fireEvent.keyDown(full, { key: "ArrowUp" });
    expect(rebuild).toHaveFocus();
    expect(rebuild).toHaveAttribute("aria-checked", "true");
  });

  it("keeps a keyboard entry point without claiming an unknown mode is selected", () => {
    render(<ReplayValidationModeSelector mode="" onModeChange={() => undefined} />);

    const radios = screen.getAllByRole("radio");
    expect(radios.map((radio) => radio.tabIndex)).toEqual([0, -1, -1]);
    expect(screen.queryByRole("radio", { checked: true })).not.toBeInTheDocument();
  });

  it("keeps click selection and prevents changes while disabled", () => {
    const change = vi.fn();
    const { rerender } = render(<ReplayValidationModeSelector mode="ReconstructOnly" onModeChange={change} />);
    const [stored, rebuild, full] = screen.getAllByRole("radio");

    fireEvent.click(rebuild);
    expect(change).toHaveBeenCalledExactlyOnceWith("RebuildManifest");

    rerender(<ReplayValidationModeSelector mode="ReconstructOnly" onModeChange={change} disabled />);
    expect(stored).toBeDisabled();
    expect(rebuild).toBeDisabled();
    expect(full).toBeDisabled();
    fireEvent.keyDown(stored, { key: "ArrowDown" });
    fireEvent.click(full);
    expect(change).toHaveBeenCalledTimes(1);
  });
});
