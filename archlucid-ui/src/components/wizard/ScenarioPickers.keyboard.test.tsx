import { fireEvent, render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import { AzureLabDemoScenarioPicker } from "./AzureLabDemoScenarioPicker";
import { InventoryDemoScenarioPicker } from "./InventoryDemoScenarioPicker";

describe("scenario selection by keyboard", () => {
  it("tabs to the selected inventory scenario and selects the next one with an arrow", () => {
    const onSelect = vi.fn();
    render(<InventoryDemoScenarioPicker platform="azure" selectedScenarioId="customer-intake-modernization" onSelectScenario={onSelect} />);
    const radios = screen.getAllByRole("radio");
    const current = screen.getByRole("radio", { checked: true });
    const next = radios[(radios.indexOf(current) + 1) % radios.length];
    expect(radios.filter((radio) => radio.tabIndex === 0)).toEqual([current]);
    current.focus();
    fireEvent.keyDown(current, { key: "ArrowRight" });
    expect(next).toHaveFocus();
    expect(onSelect).toHaveBeenCalledTimes(1);
  });

  it("leaves composing arrow keys to the input method without moving or selecting", () => {
    const onSelect = vi.fn();
    render(<InventoryDemoScenarioPicker platform="azure" selectedScenarioId="customer-intake-modernization" onSelectScenario={onSelect} />);
    const current = screen.getByRole("radio", { checked: true });
    current.focus();

    expect(fireEvent.keyDown(current, { key: "ArrowRight", isComposing: true })).toBe(true);
    expect(current).toHaveFocus();
    expect(onSelect).not.toHaveBeenCalled();
  });

  it("starts on the first Azure lab scenario when none is selected and wraps backwards", () => {
    const onSelect = vi.fn();
    render(<AzureLabDemoScenarioPicker selectedScenarioId={null} onSelectScenario={onSelect} />);
    const radios = screen.getAllByRole("radio");
    const first = radios[0];
    expect(radios.filter((radio) => radio.tabIndex === 0)).toEqual([first]);
    first.focus();
    fireEvent.keyDown(first, { key: "ArrowUp" });
    expect(radios[radios.length - 1]).toHaveFocus();
    expect(onSelect).toHaveBeenCalledExactlyOnceWith("azure-lab-messy-estate");
  });
});
