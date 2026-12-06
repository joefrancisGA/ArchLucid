import { act, fireEvent, render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";

import { FilterChipGroup } from "./filter-chip-group";

describe("filter group keyboard navigation", () => {
  it("skips both disabled and deliberately out-of-sequence controls while wrapping", () => {
    render(
      <FilterChipGroup aria-label="Evidence categories">
        <a href="/all">All</a>
        <a href="/empty" aria-disabled="true" tabIndex={-1}>No matches</a>
        <a href="/other" tabIndex={-1}>Out of sequence</a>
        <button type="button" disabled>Disabled</button>
        <button type="button" aria-disabled="true">Unavailable</button>
        <a href="/open">Open</a>
      </FilterChipGroup>,
    );

    const first = screen.getByRole("link", { name: "All" });
    const last = screen.getByRole("link", { name: "Open" });
    act(() => first.focus());
    fireEvent.keyDown(first, { key: "ArrowRight" });
    expect(last).toHaveFocus();
    fireEvent.keyDown(last, { key: "ArrowRight" });
    expect(first).toHaveFocus();
  });

  it("does not move focus during input-method composition", () => {
    render(
      <FilterChipGroup aria-label="Evidence categories">
        <a href="/all">All</a>
        <a href="/open">Open</a>
      </FilterChipGroup>,
    );
    const first = screen.getByRole("link", { name: "All" });
    first.focus();
    expect(fireEvent.keyDown(first, { key: "ArrowRight", isComposing: true })).toBe(true);
    expect(first).toHaveFocus();
  });

  it("does not consume modified keys or arrow keys in an unrelated control", () => {
    render(
      <FilterChipGroup aria-label="Evidence categories">
        <a href="/all">All</a>
        <input aria-label="Filter text" />
        <a href="/open">Open</a>
      </FilterChipGroup>,
    );

    const first = screen.getByRole("link", { name: "All" });
    act(() => first.focus());
    expect(fireEvent.keyDown(first, { key: "ArrowRight", altKey: true })).toBe(true);
    expect(first).toHaveFocus();

    const input = screen.getByRole("textbox", { name: "Filter text" });
    act(() => input.focus());
    expect(fireEvent.keyDown(input, { key: "ArrowRight" })).toBe(true);
    expect(input).toHaveFocus();
  });
});
