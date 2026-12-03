import { fireEvent, render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { OperatorSegmentedModeToolbar } from "@/components/advisory/OperatorSegmentedModeToolbar";

describe("OperatorSegmentedModeToolbar", () => {
  it("moves the pressed segment with ArrowRight when arrow keyboard is enabled", () => {
    const onTabChange = vi.fn();

    render(
      <OperatorSegmentedModeToolbar
        tabs={[
          { id: "career", label: "Career", testId: "seg-career" },
          { id: "rehearsal", label: "Rehearsal", testId: "seg-rehearsal" },
        ]}
        activeTabId="career"
        onTabChange={onTabChange}
        ariaLabel="Working execution door"
        enableArrowKeyboard
      />,
    );

    fireEvent.keyDown(screen.getByTestId("seg-career"), { key: "ArrowRight" });

    expect(onTabChange).toHaveBeenCalledWith("rehearsal");
  });

  it("uses primary fill for the active segment when visualVariant is emphasized", () => {
    render(
      <OperatorSegmentedModeToolbar
        tabs={[
          { id: "career", label: "Record", testId: "seg-career" },
          { id: "rehearsal", label: "Practice", testId: "seg-rehearsal" },
        ]}
        activeTabId="career"
        onTabChange={vi.fn()}
        ariaLabel="Review type"
        visualVariant="emphasized"
      />,
    );

    expect(screen.getByTestId("seg-career")).toHaveAttribute("aria-current", "true");
    expect(screen.getByTestId("seg-rehearsal")).not.toHaveAttribute("aria-current");
  });

  it("does not move segments with arrows when arrow keyboard is off", () => {
    const onTabChange = vi.fn();

    render(
      <OperatorSegmentedModeToolbar
        tabs={[
          { id: "career", label: "Career", testId: "seg-career" },
          { id: "rehearsal", label: "Rehearsal", testId: "seg-rehearsal" },
        ]}
        activeTabId="career"
        onTabChange={onTabChange}
        ariaLabel="Working execution door"
      />,
    );

    fireEvent.keyDown(screen.getByTestId("seg-career"), { key: "ArrowRight" });

    expect(onTabChange).not.toHaveBeenCalled();
  });

  it("skips disabled segments and moves focus from the current button", () => {
    const onTabChange = vi.fn();

    render(
      <OperatorSegmentedModeToolbar
        tabs={[
          { id: "first", label: "First" },
          { id: "unavailable", label: "Unavailable", disabled: true },
          { id: "last", label: "Last" },
        ]}
        activeTabId="first"
        onTabChange={onTabChange}
        ariaLabel="Review mode"
        enableArrowKeyboard
      />,
    );

    const first = screen.getByRole("button", { name: "First" });
    const last = screen.getByRole("button", { name: "Last" });
    first.focus();

    fireEvent.keyDown(first, { key: "ArrowRight" });

    expect(onTabChange).toHaveBeenCalledExactlyOnceWith("last");
    expect(last).toHaveFocus();

    fireEvent.keyDown(last, { key: "ArrowLeft" });

    expect(onTabChange).toHaveBeenLastCalledWith("first");
    expect(first).toHaveFocus();
  });
});
